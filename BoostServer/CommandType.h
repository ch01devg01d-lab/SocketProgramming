#pragma once

enum class CommandType {
	LOGIN,
	CONNECT,
	MSG,
	DISCONNECT,
	LOGOUT,
	FILE,
	UNKNOWN
};

CommandType parseCommand(const std::string& cmd) {
	if (cmd == "LOGIN") return CommandType::LOGIN;
	if (cmd == "CONNECT") return CommandType::CONNECT;
	if (cmd == "MSG") return CommandType::MSG;
	if (cmd == "DISCONNECT") return CommandType::DISCONNECT;
	if (cmd == "LOGOUT") return CommandType::LOGOUT;
	if (cmd == "FILE") return CommandType::FILE;
	return CommandType::UNKNOWN;
}