#include "Client.h"
#include <thread>
#include <iostream>
#include <string>
#include <fstream>
#include "../include/json.hpp"
using namespace std;
using json = nlohmann::json;
int main() {
	Client client;

	while (true) {
		ifstream inFile("config.json");
		if (!inFile.is_open()) {
			cerr << "Failed to open config.json" << endl;
			return -1;
		}
		json config;
		inFile >> config; // ifstream ¡æ json ÆÄ½Ì
		inFile.close();

		string ip = config["server"]["ip"];
		int port = config["server"]["port"];

		if (!client.initWinSock()) return -1;
		if (!client.createSocket()) return -1;
		if (!client.connectServer(ip.c_str(), port)) return -1;

		cout << "Connected with Server..." << endl;

		string id;
		cout << "Enter ID: ";
		getline(cin, id);

		client.login(id);

		thread t2(&Client::recvLoop, &client);
		std::this_thread::sleep_for(std::chrono::milliseconds(500));
		thread t1(&Client::sendLoop, &client);

		t1.join();
		t2.join();
	}
	client.cleanup();
	return 0;
}