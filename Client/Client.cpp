#include "Client.h"
#include <iostream>
#include <string>

Client::Client() : sock(INVALID_SOCKET) {}
Client::~Client() {
	cleanup();
}

bool Client::initWinSock() {
	WSADATA wsa;
	if (WSAStartup(MAKEWORD(2, 2), &wsa) != 0) {
		std::cerr << "WSAStartup failed" << std::endl;
		return false;
	}
	return true;
}
bool Client::createSocket() {
	sock = socket(AF_INET, SOCK_STREAM, 0);
	if (sock == INVALID_SOCKET) {
		std::cerr << "Socket creation failed" << std::endl;
		return false;
	}
	return true;
}
bool Client::connectServer(const char* ip, int port) {
	serverAddr.sin_family = AF_INET;
	serverAddr.sin_port = htons(port);
	inet_pton(AF_INET, ip, &serverAddr.sin_addr);

	if (connect(sock, (sockaddr*)&serverAddr, sizeof(serverAddr)) == SOCKET_ERROR) {
		std::cerr << "Connect failed" << std::endl;
		return false;
	}
	return true;
}

void Client::login(const std::string& id) {
	myId = id;
	std::string msg = "LOGIN " + id + "\n";
	send(sock, msg.c_str(), (int)msg.size(), 0);
}

void Client::sendLoop() {
	std::cout << "\nCommands:" << std::endl;
	std::cout << "	/connect {userId}" << std::endl;
	std::cout << "	/disconnect {userId}" << std::endl;
	std::cout << "	/logout" << std::endl;
	std::cout << "	message (after pairing)" << std::endl << std::endl;

	while (true) {
		std::string input;
		std::getline(std::cin, input);

		if (input.rfind("/disconnect ", 0) == 0) {
			std::string target = input.substr(12);
			std::string msg = "DISCONNECT " + target + "\n";
			send(sock, msg.c_str(), (int)msg.size(), 0);
		}
		else if (input.rfind("/connect ", 0) == 0) {
			std::string target = input.substr(9);
			std::string msg = "CONNECT " + target + "\n";
			send(sock, msg.c_str(), (int)msg.size(), 0);
		}
		else if (input == "/logout") {
			std::cout << "[LOGOUT] " << myId << std::endl;
			std::string msg = "LOGOUT";
			send(sock, msg.c_str(), (int)msg.size(), 0);
			closesocket(sock);
			break;
		}
		else {
			std::string msg = "MSG " + input + "\n";
			send(sock, msg.c_str(), (int)msg.size(), 0);
		}
	}
}
void Client::recvLoop() {
	char buffer[1024];
	while (true) {
		int recvSize = recv(sock, buffer, sizeof(buffer), 0);
		if (recvSize <= 0) break;
		buffer[recvSize] = '\0';
		std::string msg(buffer);
		if (msg.rfind("USER_LIST", 0) == 0) {
			std::cout << msg;
		}
		std::cout << "recv >> " << buffer;
	}
}

void Client::cleanup() {
	if (sock != INVALID_SOCKET) {
		closesocket(sock);
		sock = INVALID_SOCKET;
	}
	WSACleanup();
}