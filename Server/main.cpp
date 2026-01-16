#include "Server.h"
#include <iostream>
#include <fstream>
using namespace std;

const int port = 8080;
int main() {
	Server server;
	if (!server.initWinSock()) return -1;
	if (!server.createSocket()) return -1;
	if (!server.bindSocket(port)) return -1;
	if (!server.listenSocket()) return -1;
	cout << "Listening on port " << port << "..." << endl;
	server.run();

	//ofstream outFile("data.txt");
	//if (outFile.is_open()) {
	//	outFile << "최지은 28" << endl;
	//	outFile << "김철수 22" << endl;
	//	outFile.close();
	//}

	//ifstream inFile("data.txt");
	//string name;
	//int age;
	//if (inFile.is_open()) {
	//	/*
	//		inFile >> name >> age 의 반환값은 ifstream& 입니다.
	//		이 스트림 객체는 조건문에서 자동으로 bool로 변환됩니다.
	//	*/
	//	while (inFile >> name >> age) {
	//		cout << "이름: " << name << ", 나이: " << age << endl;
	//	}
	//	inFile.close();
	//}

	return 0;
}