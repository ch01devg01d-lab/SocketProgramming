#pragma once
#include <boost/asio.hpp>
#include <memory>
#include <vector>     
#include <deque>
class Server;
enum class RecvState {
	Command,   // 텍스트 명령 모드
	File       // 파일 수신 모드
};

class Session : public std::enable_shared_from_this<Session> {
private:
	// 클라이언트와 통신할 소켓
	boost::asio::ip::tcp::socket socket;
	Server& server;
	std::string readBuffer;

	// 파일 전송 상태
	std::size_t remainingFileSize = 0;
	std::vector<char> fileBuffer;
	std::shared_ptr<Session> filePeer;
	RecvState recvState = RecvState::Command;
	//bool writing = false;
	//std::deque<std::vector<char>> writeQueue;


	// recv 호출
	void doReadLine();
	void handleCommand(const std::string& line);
public:
	Session(boost::asio::ip::tcp::socket socket, Server& server);

	// 클라이언트와 통신할 소켓의 recv 호출
	void start();
	// 클라이언트 소켓에게 메세지 전송
	void send(const std::string&);
	// raw 데이터 전송 (파일용)
	void sendRaw(const char*, std::size_t);
	// 클라이언트와 통신할 소켓에 접근 
	boost::asio::ip::tcp::socket& getSocket();
	// 파일 전송
	void forwardFile();
};
