#pragma once
#pragma once
#include <WinSock2.h>
#include <WS2tcpip.h>
#include <string>
#pragma comment(lib, "ws2_32.lib")

class Client {
private:
	SOCKET sock;
	sockaddr_in serverAddr;
	std::string myId;
public:
	Client();
	~Client();

	bool initWinSock();
	bool createSocket();
	bool connectServer(const char* ip, int port);

	void login(const std::string&);
	void sendLoop();
	void recvLoop();
	void cleanup();
};