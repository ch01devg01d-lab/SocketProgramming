using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Client_WPF.Services
{
    public class ChatClient
    {
        private TcpClient client;
        private NetworkStream stream;

        public event Action<string> MessageReceived;
        public event Action<string[]> UserList;
        public event Action<string> ConnectRequestReceived;
        public event Action<string> ConnectRequestDenied;
        public event Action<string> ReceiveError;
        public event Action<string, string> FileReceived;

        private readonly StringBuilder _recvBuffer = new StringBuilder();

        // 파일 수신 상태
        private bool receivingFile = false;
        private string currentFileName;
        private string savedFilePath;
        private long remainingFileSize;
        private FileStream fileStream;
        public void Cleanup()
        {
            try { stream?.Close(); } catch { }
            try { client?.Close(); } catch { }
        }

        // msg : \n 제거된 완전한 한 줄 메시지
        private void HandleMessage(string msg)
        {
            if (msg.StartsWith("FILE "))
            {
                if (receivingFile) return;
                string[] parts = msg.Split(' ');
                if (parts.Length != 3)
                    throw new Exception("Invalid FILE header");

                currentFileName = parts[1];
                remainingFileSize = long.Parse(parts[2]);

                string saveDir = Path.Combine(
                                Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments),
                                "ChatFiles");
                Directory.CreateDirectory(saveDir);
                savedFilePath = Path.Combine(saveDir, currentFileName);

                // FileMode.Create : 새로 생성(있으면 덮어씀)
                // FileAccess.Write : 쓰기 전용
                fileStream = new FileStream(savedFilePath, FileMode.Create, FileAccess.Write);
                receivingFile = true;
            }
            else if (msg == "USER_LIST" || msg.StartsWith("USER_LIST "))
            {
                string data = msg.Length > 10 ? msg.Substring(10).Trim() : "";

                string[] users = data.Length == 0
                    ? Array.Empty<string>()
                    : data.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);

                UserList?.Invoke(users);
            }
            else if(msg.StartsWith("CONNECT with "))
            {
                string connectedUser = msg.Length > 13 ? msg.Substring(13).Trim() : "";
                ConnectRequestReceived?.Invoke(connectedUser);
            }
            else if(msg.StartsWith("DISCONNECT with "))
            {
                string user = msg.Length > 16 ? msg.Substring(16).Trim() : "";
                ConnectRequestDenied?.Invoke(user);
            }
            else
            {
                MessageReceived?.Invoke(msg);
            }
        }
        private async Task SendMessage(string msg)
        {
            if (stream == null)
                throw new InvalidOperationException("서버에 연결되어 있지 않습니다.");

            byte[] data = Encoding.UTF8.GetBytes(msg);
            await stream.WriteAsync(data, 0, data.Length);
        }

        public async Task ConnectToServer(string ip, int port)
        {
            client = new TcpClient();
            await client.ConnectAsync(ip, port);
            stream = client.GetStream();
        }

        public async Task StartReceive()
        {
            byte[] buffer = new byte[4096];

            try
            {
                while (true)
                {
                    // buffer 안에는 메세지, 파일이 섞여있을 수 있음
                    int size = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (size <= 0) throw new IOException("서버 연결 종료");
                    
                    int offset = 0;
                    while (offset < size)
                    {
                        if (receivingFile)
                        {
                            // 두 값 중 작은 값을 골라 실제로 파일에 쓸 바이트 수를 정함
                            // 남은 값 vs size
                            long toWrite = Math.Min(remainingFileSize, size - offset);
                            fileStream.Write(buffer, offset, (int)toWrite);
                            remainingFileSize -= toWrite;
                            offset += (int)toWrite;

                            if (remainingFileSize == 0)
                            {
                                fileStream.Close();

                                string finishedFileName = currentFileName;
                                string finishedFilePath = savedFilePath;

                                fileStream = null;
                                receivingFile = false;
                                currentFileName = null;
                                savedFilePath = null;
                                remainingFileSize = 0;

                                FileReceived?.Invoke(finishedFileName, finishedFilePath);
                            }
                        }
                        else
                        {
                            // string GetString(byte[] bytes, int index, int count)
                            // index 시작 위치 / count 변환할 바이트 수
                            string chunk = Encoding.UTF8.GetString(buffer, offset, size - offset);
                            _recvBuffer.Append(chunk);
                            offset = size;

                            // 개행 문자(\n)가 있는 만큼 반복 처리
                            while (true)
                            {
                                // 처음 개행 문자를 만나기 전 index 반환
                                int newlineIndex = _recvBuffer.ToString().IndexOf('\n');
                                if (newlineIndex < 0) break;

                                // 0~개행문자 전까지 추출
                                string line = _recvBuffer
                                    .ToString(0, newlineIndex)
                                    .Trim();

                                // 0~개행문자
                                _recvBuffer.Remove(0, newlineIndex + 1);

                                HandleMessage(line);
                            }
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                ReceiveError?.Invoke(ex.Message);
            }
        }

        public Task SendLoginMSG(String id)
        {
            return SendMessage($"LOGIN {id}\n");
        }

        public Task SendConnectRequestMSG(string targetId)
        {
            return SendMessage($"CONNECT {targetId}\n");
        }
        public Task SendChatMSG(string message)
        {
            return SendMessage($"MSG {message}\n");
        }

        public Task SendDisconnectMSG(string targetId)
        {
            return SendMessage($"DISCONNECT {targetId}\n");
        }

        public async Task SendLogoutMSG()
        {
            await SendMessage("LOGOUT\n");
        }

        public async Task SendFile(string filePath)
        {
            FileInfo fi = new FileInfo(filePath);
            string header = $"FILE {fi.Name} {fi.Length}\n";

            // 파일 헤더 전송
            byte[] headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            byte[] buffer = new byte[4096];
            int read;
            // using → 전송 끝나면 자동 close
            using (FileStream fs = File.OpenRead(filePath))
            {
                while ((read = await fs.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await stream.WriteAsync(buffer, 0, read);
                }
            }
        }
    }
}