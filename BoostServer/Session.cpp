#include "Session.h"
#include "Server.h"
#include "CommandType.h"
#include <iostream>
#include <sstream>
using boost::asio::ip::tcp;

Session::Session(tcp::socket socket, Server& server)
	: socket(std::move(socket)), server(server), fileBuffer(4096) {
}

void Session::start() {
	doReadLine();
}

tcp::socket& Session::getSocket() {
	return socket;
}

void Session::doReadLine() {

	auto self = shared_from_this();

	// “소켓에서 데이터를 읽다가 '\n'이 나올 때까지 읽고 해당 메세지를 판별하는 메소드를 호출”
	boost::asio::async_read_until(
		socket,
		boost::asio::dynamic_buffer(readBuffer),
		'\n',
		// length: readBuffer에 쌓인 바이트 수
		[this, self](boost::system::error_code ec, std::size_t length) {

			// 다음 메세지를 위해 버퍼에 쌓인 데이터를 비워준다.
			std::string line = readBuffer.substr(0, length);
			readBuffer.erase(0, length);
			if (!line.empty() && line.back() == '\n') line.pop_back();

			// 메세지 판별
			handleCommand(line);
			// 파일 전송 중에도 텍스트용 async_read_until이 살아 있어서
			// 하나의 socket에 read가 2개 걸리고, 그 순간 연결이 터진다.
			// async_read_some를 돌릴 땐 호출x
			if (recvState == RecvState::Command) doReadLine();

		}
	);
}

void Session::handleCommand(const std::string& line) {
	std::istringstream iss(line);
	std::string cmdStr;
	iss >> cmdStr;

	CommandType cmd = parseCommand(cmdStr);

	switch (cmd)
	{
	case CommandType::LOGIN: {
		std::string id;
		iss >> id;
		server.login(id, shared_from_this());
		break;
	}
	case CommandType::CONNECT: {
		std::string target;
		iss >> target;
		server.pairRequest(shared_from_this(), target);
		break;
	}
	case CommandType::MSG: {
		std::string content;
		getline(iss >> std::ws, content);
		server.sendToPaired(shared_from_this(), content);
		break;
	}
	case CommandType::DISCONNECT: {
		std::string target;
		iss >> target;
		server.disconnectClient(shared_from_this(), target);
		break;
	}
	case CommandType::LOGOUT: {
		server.logout(shared_from_this());
		break;
	}
	case CommandType::FILE: {
		std::string name;
		int size;
		iss >> name >> size;
		auto peer = server.forwardFileHeader(shared_from_this(), name, size);
		if (!peer) break;
		remainingFileSize = size;
		recvState = RecvState::File;
		filePeer = peer;
		forwardFile();
		break;
	}
	default:
		break;
	}
}

void Session::send(const std::string& msg) {
	auto self = shared_from_this();
	auto buffer = std::make_shared<std::string>(msg);

	boost::asio::async_write(
		socket,
		boost::asio::buffer(*buffer),
		[this, self, buffer](boost::system::error_code ec, std::size_t) {
			if (ec) {
				std::cerr << "[SEND] error" << std::endl;
				return;
			}
		}
	);
}

void Session::sendRaw(const char* data, std::size_t size) {
	auto self = shared_from_this();
	// data 수명 보장
	auto buffer = std::make_shared<std::vector<char>>(data, data + size);

	boost::asio::async_write(
		socket,
		boost::asio::buffer(*buffer),
		[this, self, buffer](boost::system::error_code ec, std::size_t) {
			if (ec) {
				std::cerr << "[SEND RAW] error" << std::endl;
			}
		}
	);
}

void Session::forwardFile() {
	auto self = shared_from_this();

	socket.async_read_some(
		boost::asio::buffer(fileBuffer),
		[this, self](boost::system::error_code ec, std::size_t bytesRead) {
			if (ec) {
				std::cerr << "[FILE] read error" << std::endl;
				return;
			}
			std::size_t toSend = std::min(bytesRead, remainingFileSize);
			filePeer->sendRaw(fileBuffer.data(), toSend);
			remainingFileSize -= toSend;

			// 읽어야할 byte가 더 있다면
			if (remainingFileSize > 0)
				forwardFile();
			// 다 읽었다면
			else {
				recvState = RecvState::Command;
				remainingFileSize = 0;
				// async_read_until 재계
				doReadLine();
			}
		}
	);
}
