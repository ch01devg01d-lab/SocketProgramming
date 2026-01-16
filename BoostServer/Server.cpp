#include <iostream>
#include "Server.h"
#include "Session.h"
using boost::asio::ip::tcp;

/// <summary>
/// WinSock에서 처럼 초기화하는 단계가 필요x
/// </summary>
/// <param name="port"></param>
Server::Server(short port) : io(), acceptor(io) {
	// 서버 소켓 생성 및 포트 할당
	// 1. endpoint 생성
	tcp::endpoint endpoint(tcp::v4(), port);
	// 2. endpoint 할당
	acceptor.open(endpoint.protocol());
	acceptor.bind(endpoint);
	// 3. listen 시작
	acceptor.listen();

	std::cout << "Server listening on port " << port << std::endl;
	startAccept();
}

void Server::startAccept() {
	auto session = std::make_shared<Session>(tcp::socket(io), *this);
	// “클라이언트 소켓이 연결을 요청하면 해당 소켓의 recv를 호출”
	acceptor.async_accept(
		session->getSocket(),
		[this, session](boost::system::error_code ec) {

			if (!ec) {
				try {
					auto ep = session->getSocket().remote_endpoint();

					std::cout << "[Client Connected]\n";
					std::cout << "  IP   : " << ep.address().to_string() << "\n";
					std::cout << "  Port : " << ep.port() << "\n";
					std::cout << "  Socket FD : "
						<< session->getSocket().native_handle() << "\n";
				}
				catch (const std::exception& e) {
					std::cerr << "[Endpoint Error] " << e.what() << std::endl;
				}

				session->start();
			}
			// 다시 대기
			startAccept();
		}
	);
}

void Server::run() {
	io.run();
}
void Server::login(const std::string& id, std::shared_ptr<Session> s) {
	std::lock_guard<std::mutex> lock(clientMutex);

	if (idToSession.count(id)) {
		s->send("LOGIN_FAIL Duplicate ID\n");
		return;
	}
	// id 와 session을 쌍으로 저장해 놓기
	idToSession[id] = s;
	sessionToId[s] = id;

	std::cout << "[LOGIN] " << id << std::endl;

	// 서버에 접속해 있는 유저 list를 0.1초 이후에 보내기 
	// LOGIN_OK로 인해 수신 못 받을 수도 있음
	std::thread([this]() {
		std::this_thread::sleep_for(std::chrono::milliseconds(100));
		broadcastUserList();
		}).detach();
}

void Server::broadcastUserList() {
	std::lock_guard<std::mutex> lock(clientMutex);

	// 서버에 참여한 모든 유저에게 
	for (auto& target : sessionToId) {
		auto targetSession = target.first;
		std::string msg = "USER_LIST ";
		bool first = true;
		// 자기 자신을 제외한 다른 유저의 id 보내기
		for (auto& p : sessionToId) {
			if (p.first == targetSession) continue;
			if (!first) msg += "|";
			msg += p.second;
			first = false;
		}
		msg += "\n";
		targetSession->send(msg);
	}
}
void Server::logout(std::shared_ptr<Session> sender) {
	std::lock_guard<std::mutex> lock(clientMutex);

	// sessionToId 와 idToSession 에서 없애기
	std::string myId; // debug용
	auto me = sessionToId.find(sender);
	if (me == sessionToId.end()) return; // 이미 없으면 
	myId = me->second;
	sessionToId.erase(me->first);
	idToSession.erase(myId);
	std::cout << "[LOGOUT] " << myId << std::endl;
	broadcastUserList();
}
void Server::pairRequest(std::shared_ptr<Session> sender, const std::string& targetId) {
	std::lock_guard<std::mutex> lock(clientMutex);

	if (pairMap.count(sender)) return;

	// idToSession에서 targetId의 session을 찾음
	auto it = idToSession.find(targetId);
	if (it == idToSession.end()) return;

	auto target = it->second;
	// 1대1 통신을 위해 이미 등록이 되어 있으면 return
	if (pairMap.count(target)) return;
	// pairMap 에 sender를 key로 저장
	pairMap[sender] = target;
	// pairMap 에 target을 key로 저장
	pairMap[target] = sender;
	auto meId = sessionToId.find(sender);
	if (meId == sessionToId.end()) return;
	target->send("CONNECT with " + meId->second + "\n");
	std::cout << "[PAIR] " << meId->second << " <-> " << targetId << std::endl;
}

/// <summary>
/// 1대1 통신 끊기
/// </summary>
/// <param name="sender"></param>
/// <param name="targetId"></param>
void Server::disconnectClient(std::shared_ptr<Session> sender, const std::string& targetId) {
	{
		std::lock_guard<std::mutex> lock(clientMutex);

		// pairMap에서 1대1 연결된 것이 있는지 확인
		auto pairIt = pairMap.find(sender);
		if (pairIt == pairMap.end()) {
			broadcastUserList();
			return;
		}

		// peerSession으로 연결된 target의 id 알아내기
		auto peerSession = pairIt->second;
		auto peerIt = sessionToId.find(peerSession);
		if (peerIt == sessionToId.end()) {
			broadcastUserList();
			return;
		}

		// targetId 와 다르면 올바르지 않은 disconnect
		if (peerIt->second != targetId) {
			std::cout << "[Disconnect] targetId mismatch" << std::endl;
			broadcastUserList();
			return;
		}

		// sender의 id 알아내기
		auto myIt = sessionToId.find(sender);
		if (myIt == sessionToId.end()) {
			broadcastUserList();
			return;
		}

		std::string myId = myIt->second;
		std::string peerId = peerIt->second;
		pairMap.erase(sender);
		pairMap.erase(peerSession);
		std::cout << "[Disconnect] " << myId << " with " << peerId << std::endl;
		peerSession->send("DISCONNECT with " + myId + "\n");
	}
	broadcastUserList();
}

/// <summary>
/// 1대1 연결이 이루어진 상대방에게 메세지보내기
/// </summary>
/// <param name=""></param>
/// <param name=""></param>
void Server::sendToPaired(std::shared_ptr<Session> sender, const std::string& msg) {
	std::lock_guard<std::mutex> lock(clientMutex);
	if (!pairMap.count(sender)) return;
	pairMap[sender]->send(msg + "\n");
}

std::shared_ptr<Session> Server::forwardFileHeader(std::shared_ptr<Session> sender,
	const std::string& fileName,
	int fileSize) {
	std::lock_guard<std::mutex> lock(clientMutex);

	if (!pairMap.count(sender)) return nullptr;

	auto peer = pairMap[sender];
	peer->send("FILE " + fileName + " " + std::to_string(fileSize) + "\n");
	return peer;
}

