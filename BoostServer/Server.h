#pragma once
#include <boost/asio.hpp>
#include <vector>
#include <mutex>
#include <unordered_map>

class Session;

/// <summary>
/// 연결 관계만을 관리
/// </summary>
class Server {
private:
	// 비동기 I/O 작업을 실행·관리하는 “이벤트 루프(작업 관리자)”
	boost::asio::io_context io;
	// TCP 연결을 받아들이는(accept) 소켓
	boost::asio::ip::tcp::acceptor acceptor;

	// id와 Session을 통해 클라이언트 구분
	std::unordered_map<std::string, std::shared_ptr<Session>> idToSession;
	std::unordered_map<std::shared_ptr<Session>, std::string> sessionToId;

	// 1:1 통신을 위한 Map
	std::unordered_map<std::shared_ptr<Session>, std::shared_ptr<Session>> pairMap;

	// datarace 방지를 위한 mutex
	std::mutex clientMutex;

	void startAccept();

public:
	Server(short port);

	void run(); // 클라리언트 연결 요청을 듣는 것을 시작하는 함수
	void login(const std::string&, std::shared_ptr<Session>);
	void logout(std::shared_ptr<Session>);
	void pairRequest(std::shared_ptr<Session>, const std::string&);
	void disconnectClient(std::shared_ptr<Session>, const std::string&);
	void sendToPaired(std::shared_ptr<Session>, const std::string&);
	std::shared_ptr<Session> forwardFileHeader(std::shared_ptr<Session>, const std::string&, int);

	void broadcastUserList();
};