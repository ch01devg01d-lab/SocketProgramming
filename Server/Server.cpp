#include "Server.h"
#include <iostream>
#include <sstream>

Server::Server() : serverSocket(INVALID_SOCKET) {}
Server::~Server() { cleanup(); }
bool Server::initWinSock() {
	WSADATA wsa;
	// Winsock 라이브러리를 초기화
	// Winsock 2.2 버전 사용
	if (WSAStartup(MAKEWORD(2, 2), &wsa) != 0) {
		std::cerr << "WSAStartup failed" << std::endl;
		return false;
	}
	return true;
}
bool Server::createSocket() {
	// SOCK_STREAM : TCP 연결 지향형
	// 0으로 두면 타입에 맞는 기본 프로토콜 선택
	serverSocket = socket(AF_INET, SOCK_STREAM, 0);
	if (serverSocket == INVALID_SOCKET) {
		std::cerr << "Socket creation failed" << std::endl;
		return false;
	}
	return true;
}
bool Server::bindSocket(int port) {
	// IPv4 사용
	serverAddr.sin_family = AF_INET;
	// 포트 번호 설정, htons = host → network byte order
	serverAddr.sin_port = htons(port);
	// 모든 로컬 IP에서 접속 허용
	serverAddr.sin_addr.s_addr = INADDR_ANY;
	/*
	serverAddr은 IPv4 전용 구조체
	sockaddr은 범용 타입
	따라서 sockaddr_in* → sockaddr*로 형 변환 필요
	*/
	if (bind(serverSocket, (sockaddr*)&serverAddr, sizeof(serverAddr)) == SOCKET_ERROR) {
		std::cerr << "ServerSocket bind failed" << std::endl;
		return false;
	}
	return true;
}
bool Server::listenSocket() {
	if (listen(serverSocket, SOMAXCONN) == SOCKET_ERROR) {
		std::cerr << "Listen failed" << std::endl;
		return false;
	}
	return true;
}

void Server::run() {
	std::cout << "Server running..." << std::endl;

	while (true) {
		sockaddr_in clientAddr{}; // 모든 멤버를 0으로 초기화
		int addrLen = sizeof(clientAddr);
		// 서버 소켓에 들와서 Queue에 쌓여있는 연결 요청을 수락
		// 새로운 클라이언트 소켓 생성
		SOCKET clientSocket = accept(serverSocket, (sockaddr*)&clientAddr, &addrLen);
		if (clientSocket == INVALID_SOCKET) {
			std::cerr << "Accept failed" << std::endl;
			continue;
		}
		{
			// data race 방지
			// 생성 시 lock, 소멸 시 unlock 자동 호출
			std::lock_guard<std::mutex> lock(clientMutex);
		}
		char ip[INET_ADDRSTRLEN];
		inet_ntop(AF_INET, &clientAddr.sin_addr, ip, sizeof(ip));

		std::cout << "[Client Connected]" << std::endl;
		std::cout << "  IP   : " << ip << std::endl;
		std::cout << "  Port : " << ntohs(clientAddr.sin_port) << std::endl;
		std::cout << "  Socket ID : " << clientSocket << std::endl;

		// 클래스 멤버 함수를 쓰레드에서 실행하려면 객체 포인터/참조 필요
		// &Server::handleClient → 멤버 함수 포인터
		// &server → 멤버 함수가 호출될 객체
		// clientSocket → 함수 인자
		std::thread(&Server::handleClient, this, clientSocket).detach();
	}
}
void Server::handleClient(SOCKET clientSocket) {
	char buffer[4096]{};
	std::string myId;
	while (true) {
		int recvSize = recv(clientSocket, buffer, sizeof(buffer), 0);
		if (recvSize > 0) {
			buffer[recvSize] = '\0';
			std::string msg(buffer);

			std::istringstream iss(msg);
			std::string cmd;
			iss >> cmd;
			if (cmd == "LOGIN") {
				iss >> myId;
				login(myId, clientSocket);
			}
			else if (cmd == "CONNECT") {
				std::string targetId;
				iss >> targetId;
				pairRequest(clientSocket, targetId);
			}
			else if (cmd == "MSG") {
				std::string content;
				getline(iss >> std::ws, content);
				sendToPairedClient(clientSocket, content + "\n");
			}
			else if (cmd == "DISCONNECT") {
				std::string targetId;
				iss >> targetId;
				disconnectClient(clientSocket, targetId);
			}
			else if (cmd == "LOGOUT") {
				logout(clientSocket);
				break;
			}
			else if (cmd == "FILE") {
				std::string filename;
				int filesize;
				iss >> filename >> filesize;
				forwardFile(clientSocket, filename, filesize);
			}
		}
		else if (recvSize == 0) {
			std::cout << "[Server] Client disconnected" << std::endl;
			logout(clientSocket);
			break;
		}
		else {
			std::cerr << "[Server] recv error" << std::endl;
			logout(clientSocket);
			break;
		}
	}
	// 소켓 종료
	closesocket(clientSocket);
}
void Server::login(const std::string& id, SOCKET sock) {
	std::lock_guard<std::mutex> lock(clientMutex);
	if (idToSocket.count(id)) {
		std::string msg = "LOGIN_FAIL Duplicate ID\n";
		send(sock, msg.c_str(), (int)msg.size(), 0);
		return;
	}
	idToSocket[id] = sock;
	socketToId[sock] = id;
	std::cout << "[LOGIN] " << id << std::endl;
	std::string ok = "LOGIN_OK\n";
	send(sock, ok.c_str(), (int)ok.size(), 0);

	std::thread([this]() {
		std::this_thread::sleep_for(std::chrono::milliseconds(100));
		broadcastUserList();
		}).detach();
}

void Server::broadcastUserList() {
	for (const auto& target : socketToId) {
		SOCKET targetSock = target.first;
		std::string msg = "USER_LIST ";
		bool first = true;

		for (const auto& pair : socketToId) {
			if (pair.first == targetSock) continue;
			if (!first) msg += "|";
			msg += pair.second;
			first = false;
		}
		msg += "\n";
		send(targetSock, msg.c_str(), (int)msg.size(), 0);
	}
}

void Server::sendToPairedClient(SOCKET sender, const std::string& msg) {
	std::lock_guard<std::mutex> lock(clientMutex);
	auto it = pairMap.find(sender);
	if (it == pairMap.end()) return;

	SOCKET peer = it->second;
	send(peer, msg.c_str(), (int)msg.length(), 0);
}

void Server::pairRequest(SOCKET sender, const std::string& targetId) {
	std::lock_guard<std::mutex> lock(clientMutex);

	if (pairMap.count(sender)) {
		std::cout << "[ERROR] already paired : " << sender << std::endl;
		return;
	}

	auto it = idToSocket.find(targetId);
	if (it == idToSocket.end()) {
		std::cout << "[ERROR] user not found : " << it->first << std::endl;
		return;
	}

	SOCKET target = it->second;

	if (pairMap.count(target)) {
		std::cout << "[ERROR] target busy : " << it->first << std::endl;
		return;
	}
	pairMap[sender] = target;
	pairMap[target] = sender;

	std::cout << "[PAIR] " << sender << " <-> " << target << std::endl;
}
void Server::disconnectClient(SOCKET sock, const std::string& targetId) {
	std::lock_guard<std::mutex> lock(clientMutex);

	auto pairIt = pairMap.find(sock);
	if (pairIt == pairMap.end()) {
		broadcastUserList();
		return;
	}

	SOCKET peerSock = pairIt->second;
	auto peerIdIt = socketToId.find(peerSock);
	if (peerIdIt == socketToId.end()) {
		broadcastUserList();
		return;
	}

	if (peerIdIt->second != targetId) {
		std::cout << "[Disconnect] targetId mismatch" << std::endl;
		broadcastUserList();
		return;
	}
	auto myIdIt = socketToId.find(sock);
	if (myIdIt == socketToId.end()) {
		broadcastUserList();
		return;
	}

	std::string myId = myIdIt->second;
	std::string peerId = peerIdIt->second;

	// pair 해제
	pairMap.erase(sock);
	pairMap.erase(peerSock);

	std::cout << "[Disconnect] " << myId << " with " << peerId << std::endl;

	// 결과 메시지 전송
	//std::string msgToMe = "DISCONNECTED " + peerId + "\n";
	//std::string msgToPeer = "DISCONNECTED " + myId + "\n";

	//send(sock, msgToMe.c_str(), (int)msgToMe.size(), 0);
	//send(peerSock, msgToPeer.c_str(), (int)msgToPeer.size(), 0);
	broadcastUserList();
}

void Server::logout(SOCKET sock) {

	std::string id;
	auto idIt = socketToId.find(sock);
	if (idIt != socketToId.end()) {
		id = idIt->second;

		socketToId.erase(idIt);
	}

	if (!id.empty()) {
		idToSocket.erase(id);
	}
	std::cout << "[LOGOUT] " << id << std::endl;
	broadcastUserList();
}

void Server::forwardFile(SOCKET sender, const std::string& filename, int filesize) {
	SOCKET peer = pairMap[sender];
	if (peer == INVALID_SOCKET) return;

	// 파일 헤더 전송
	std::string header = "FILE " + filename + " " + std::to_string(filesize) + "\n";
	send(peer, header.c_str(), header.size(), 0);

	char buffer[4096];
	int remaining = filesize;
	while (remaining > 0) {
		// min(4096, remaining) : 최대 4096 바이트
		int chunk = recv(sender, buffer, min(4096, remaining), 0);
		// == 0 : 정상 종료
		// < 0 : 네트워크 오류
		if (chunk <= 0) break;
		send(peer, buffer, chunk, 0);
		remaining -= chunk;
	}
}
void Server::cleanup() {
	if (serverSocket != INVALID_SOCKET) {
		closesocket(serverSocket);
		serverSocket = INVALID_SOCKET;
	}
	WSACleanup();
}