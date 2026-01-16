#pragma once
#include <WinSock2.h>
#include <WS2tcpip.h>
#include <vector>
#include <mutex>
#include <unordered_map>
#pragma comment(lib, "ws2_32.lib")

class Server {
private:
	SOCKET serverSocket;
	sockaddr_in serverAddr;

	std::unordered_map<std::string, SOCKET> idToSocket;
	std::unordered_map<SOCKET, std::string> socketToId;
	std::unordered_map<SOCKET, SOCKET> pairMap;
	std::mutex clientMutex;
	void logout(SOCKET);

	void handleClient(SOCKET);
	void disconnectClient(SOCKET, const std::string&);
	void login(const std::string&, SOCKET);
	void pairRequest(SOCKET, const std::string&);
	void sendToPairedClient(SOCKET, const std::string&);
	void forwardFile(SOCKET, const std::string&, int);
	void broadcastUserList();
	void cleanup();
public:
	Server();
	~Server();
	bool initWinSock();
	bool createSocket();
	bool bindSocket(int);
	bool listenSocket();

	void run();
};