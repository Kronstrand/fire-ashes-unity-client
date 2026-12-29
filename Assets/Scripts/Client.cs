using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
//using System.Net.WebSockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NativeWebSocket;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Windows;

public class Client
{
    GameController gameController;

    private WebSocket socket;
    public Queue<byte[]> incommingByteMessageQueue = new Queue<byte[]>();

    string receivedMessageBuffer = "";
    //private TaskCompletionSource<int> receiveTcs;

    //Socket socket;

    //private ClientWebSocket socket = new ClientWebSocket();

    // **SOCKET**
    /*public async Task StartClient(string serverIp, int serverPort, GameController gameController)
    {
        this.gameController = gameController;

        try
        {
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            await ConnectAsync(serverIp, serverPort);
        }
        catch (Exception ex)
        {
            Debug.Log($"Exception: {ex.Message}");
        }
    }

    public async Task ConnectAsync(string serverIp, int serverPort)
    {
        // Create a TCP/IP socket and connect to the server
        await socket.ConnectAsync(serverIp, serverPort);
        Debug.Log($"Connected to the server at {serverIp}:{serverPort}");
    }
    public async Task SendAsync(string messageToSend)
    {
        byte[] messageBytes = Encoding.ASCII.GetBytes(messageToSend);
        await socket.SendAsync(new ArraySegment<byte>(messageBytes), SocketFlags.None);
        Debug.Log("Sent to server: " + messageToSend);
    }

    public async Task<int> ReceiveAsyncWithSocket(byte[] buffer)
    {
        return await socket.ReceiveAsync(new ArraySegment<byte>(buffer), SocketFlags.None);
    }

    public void Dispose()
    {
        socket.Shutdown(SocketShutdown.Both);
        socket.Close();
    }*/





    // **WEBSOCKET**
    /*
    public async Task StartClient(string serverIp, int serverPort, GameController gameController)
    {
        this.gameController = gameController;

        try
        {
            var uri = new Uri($"ws://{serverIp}:{serverPort}/ws");
            await socket.ConnectAsync(uri, CancellationToken.None);
            Debug.Log($"Connected to the server at {uri}");
        }
        catch (Exception ex)
        {
            Debug.Log($"Exception: {ex.Message}");
        }
    }

    public async Task SendAsync(string messageToSend)
    {
        if (socket.State != WebSocketState.Open)
            return;

        byte[] messageBytes = Encoding.ASCII.GetBytes(messageToSend);
        await socket.SendAsync(new ArraySegment<byte>(messageBytes), WebSocketMessageType.Text, true, CancellationToken.None);
        Debug.Log("Sent to server: " + messageToSend);
    }

    public async Task<int> ReceiveAsyncWithSocket(byte[] buffer)
    {
        if (socket.State != WebSocketState.Open)
            return 0;

        var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        if (result.MessageType == WebSocketMessageType.Close)
        {
            return 0;
        }

        return result.Count;
    }

    public void Dispose()
    {
        if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
        {
            socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None).Wait();
        }
        socket.Dispose();
        Debug.Log("WebSocket closed.");
    }
    */

    public void DispatchMessageQueue()
    {
        #if !UNITY_WEBGL || UNITY_EDITOR
        socket?.DispatchMessageQueue();
        #endif
    }

    public void ProcessNextRawMessage()
    {
        if (incommingByteMessageQueue.TryDequeue(out var bytes))
            ReceiveAsync(bytes);
    }

    public async Task StartClient(string serverIp, int serverPort, bool wss, GameController gameController)
    {
        this.gameController = gameController;

        string uri;
        if (wss)
            uri = $"wss://{serverIp}:{serverPort}/ws";
        else
            uri = $"ws://{serverIp}:{serverPort}/ws";
        
        socket = new WebSocket(uri);

        socket.OnOpen += () => Debug.Log($"Connected to the server at {uri}");
        socket.OnClose += (e) => Debug.Log("WebSocket closed: " + e);
        socket.OnError += (e) =>
        {
            Debug.Log("WebSocket error: " + e);
            gameController.IncommingActions.Enqueue(
                new LoggedAction(
                    "The server is down.\nPleasy try later.", 
                    LogType.Text));
        };

        socket.OnMessage += (bytes) =>
        {
            incommingByteMessageQueue.Enqueue(bytes);
        };

        await socket.Connect();
        
    }

    public async Task SendAsync(string messageToSend)
    {
        if (socket.State != WebSocketState.Open)
            return;

        byte[] messageBytes = Encoding.ASCII.GetBytes(messageToSend);
        await socket.Send(messageBytes);
        Debug.Log("Sent to server: " + messageToSend);
    }

    public void Dispose()
    {
        if (socket != null)
        {
            if (socket.State == WebSocketState.Open || socket.State == WebSocketState.Closed)
            {
                socket.Close();
            }
            socket = null;
            Debug.Log("WebSocket closed.");
        }
    }


    public void ReceiveAsync(byte[] buffer)
    {
        string end = "$[end]";
        string inputOk = "$[validinput]";
        string inputInvalid = "$[invalid]";
        string choice = "$[choice]";
        string cancel = "$[cancel]";
        string completedMessage = "";

        receivedMessageBuffer += Encoding.ASCII.GetString(buffer, 0, buffer.Length);
        if (!receivedMessageBuffer.Contains(end))
            return;
        

        int endIndex = receivedMessageBuffer.IndexOf(end);

        if (endIndex + end.Length == receivedMessageBuffer.Length)
        {
            completedMessage = receivedMessageBuffer.Substring(0, receivedMessageBuffer.Length - end.Length);
            receivedMessageBuffer = "";
        }
        else
        {
            completedMessage = receivedMessageBuffer.Substring(0, endIndex);
            receivedMessageBuffer = receivedMessageBuffer.Substring(endIndex + end.Length);
        }

        if (completedMessage == inputOk)
        {
            gameController.AwaitingInput = false;
        }
        else if (completedMessage == inputInvalid)
        {
            gameController.GrayActiveMove(Color.white);
            gameController.QueueString(GameController.FastText("Invalid Input"));
            gameController.AwaitingInput = true;
        }
        else if (completedMessage == choice)
        {
            gameController.AwaitingInput = true;
        }
        else if (completedMessage == cancel)
        {
            gameController.AwaitingInput = false;
            gameController.NegateActiveMove(); //what if the object hasn't been added yet, how to avoid that it is added?
        }
        else
            gameController.QueueString(completedMessage);

        Debug.Log($"Message received from the server: {completedMessage}");

        receivedMessageBuffer = "";
    }

    /*
    public async Task ReceiveAsync()
    {
        string end = "$[end]";
        string inputOk = "$[validinput]";
        string inputInvalid = "$[invalid]";
        string choice = "$[choice]";
        string cancel = "$[cancel]";
        string receivedMessageBuffer = "";
        string completedMessage = "";
        while (true)
        {
            while (!receivedMessageBuffer.Contains(end))
            {
                byte[] buffer = new byte[1024];
                int received = 0;
                try
                {
                    received = await ReceiveAsyncWithSocket(buffer);
                    Debug.Log($"received {received}");
                    // Use 'received' here as needed
                }
                catch (WebSocketException wsex)
                {
                    Debug.LogError($"WebSocketException caught: {wsex.Message}");
                    // Handle websocket-specific errors here, e.g. reconnect or cleanup
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Unexpected exception caught: {ex.Message}");
                    // Handle other exceptions here
                }
                if (received == 0)
                {
                    gameController.QueueString("Connection killed by server.");
                    Dispose();
                    return;
                }
                receivedMessageBuffer += Encoding.ASCII.GetString(buffer, 0, received);
            }

            int endIndex = receivedMessageBuffer.IndexOf(end);

            if (endIndex + end.Length == receivedMessageBuffer.Length)
            {
                completedMessage = receivedMessageBuffer.Substring(0, receivedMessageBuffer.Length - end.Length);
                receivedMessageBuffer = "";
            }
            else
            {
                completedMessage = receivedMessageBuffer.Substring(0, endIndex);
                receivedMessageBuffer = receivedMessageBuffer.Substring(endIndex + end.Length);
            }

            if (completedMessage == inputOk)
            {
                gameController.AwaitingInput = false;
            }
            else if (completedMessage == inputInvalid)
            {
                gameController.QueueString(GameController.FastText("Invalid Input"));
                gameController.AwaitingInput = true;
            }
            else if (completedMessage == choice)
            {
                gameController.AwaitingInput = true;
            }
            else if (completedMessage == cancel)
            {
                gameController.AwaitingInput = false;
                gameController.NegateActiveMove(); //what if the object hasn't been added yet, how to avoid that it is added?
            }
            else
                gameController.QueueString(completedMessage);

            Debug.Log($"Message received from the server: {completedMessage}");
            if (receivedMessageBuffer == "")
                return;
        }
    */
}
