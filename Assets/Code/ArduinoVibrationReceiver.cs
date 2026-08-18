using System;
using System.Collections.Concurrent;
using System.IO.Ports;
using System.Threading;
using UnityEngine;

public enum ArduinoPaddleInput
{
    Paddle1,
    Paddle3,
    Paddle7,
    Paddle9
}

public class ArduinoVibrationReceiver : MonoBehaviour
{
    [Header("Serial Port")]
    [Tooltip("Windows 设备管理器中 Arduino 对应的端口，例如 COM3。")]
    public string portName = "COM4";

    public int baudRate = 9600;

    [Tooltip("在 Console 中显示 Arduino 发来的每条消息。调通后可以关闭。")]
    public bool logReceivedMessages = true;

    [Header("Runtime Status")]
    [SerializeField] private bool isConnected;
    [SerializeField] private string lastMessage;
    [SerializeField] private int receivedMessageCount;

    private SerialPort serialPort;
    private Thread readerThread;
    private volatile bool keepReading;
    private readonly ConcurrentQueue<ArduinoPaddleInput> inputQueue =
        new ConcurrentQueue<ArduinoPaddleInput>();
    private readonly ConcurrentQueue<string> messageQueue =
        new ConcurrentQueue<string>();
    private string pendingError;

    public bool IsConnected => isConnected;


    void OnEnable()
    {
        OpenPort();
    }


    void Update()
    {
        while (messageQueue.TryDequeue(out string message))
        {
            lastMessage = message;
            receivedMessageCount++;

            if (logReceivedMessages)
            {
                Debug.Log($"Arduino received: {message}", this);
            }
        }

        string error = Interlocked.Exchange(ref pendingError, null);

        if (!string.IsNullOrEmpty(error))
        {
            Debug.LogError(error, this);
        }
    }


    public bool TryConsumeInput(out ArduinoPaddleInput input)
    {
        return inputQueue.TryDequeue(out input);
    }


    public void OpenPort()
    {
        if (isConnected || string.IsNullOrWhiteSpace(portName))
        {
            return;
        }

        try
        {
            serialPort = new SerialPort(portName, baudRate)
            {
                NewLine = "\n",
                ReadTimeout = 200,
                DtrEnable = true
            };

            serialPort.Open();
            serialPort.DiscardInBuffer();

            keepReading = true;
            readerThread = new Thread(ReadSerialLoop)
            {
                IsBackground = true,
                Name = "Arduino Vibration Serial Reader"
            };
            readerThread.Start();

            isConnected = true;
            Debug.Log($"Arduino connected: {portName} @ {baudRate}", this);
        }
        catch (Exception exception)
        {
            ClosePort();
            Debug.LogError(
                $"Cannot open Arduino serial port {portName}: {exception.Message}",
                this
            );
        }
    }


    void ReadSerialLoop()
    {
        while (keepReading)
        {
            try
            {
                string message = serialPort.ReadLine().Trim();
                messageQueue.Enqueue(message);

                switch (message.ToUpperInvariant())
                {
                    // 保留旧 Arduino 程序兼容：VIBRATION 等同于 PADDLE_1。
                    case "VIBRATION":
                    case "PADDLE_1":
                        inputQueue.Enqueue(ArduinoPaddleInput.Paddle1);
                        break;

                    case "PADDLE_3":
                        inputQueue.Enqueue(ArduinoPaddleInput.Paddle3);
                        break;

                    case "PADDLE_7":
                        inputQueue.Enqueue(ArduinoPaddleInput.Paddle7);
                        break;

                    case "PADDLE_9":
                        inputQueue.Enqueue(ArduinoPaddleInput.Paddle9);
                        break;
                }
            }
            catch (TimeoutException)
            {
                // ReadTimeout 用于定期检查 keepReading，超时属于正常情况。
            }
            catch (Exception exception)
            {
                if (keepReading)
                {
                    Interlocked.Exchange(
                        ref pendingError,
                        $"Arduino serial read failed: {exception.Message}"
                    );
                }

                break;
            }
        }
    }


    public void ClosePort()
    {
        keepReading = false;

        if (serialPort != null)
        {
            try
            {
                if (serialPort.IsOpen)
                {
                    serialPort.Close();
                }
            }
            catch (Exception)
            {
                // 退出播放时端口可能已被系统断开。
            }
        }

        if (readerThread != null && readerThread.IsAlive)
        {
            readerThread.Join(500);
        }

        readerThread = null;
        serialPort = null;
        isConnected = false;
    }


    void OnDisable()
    {
        ClosePort();
    }


    void OnApplicationQuit()
    {
        ClosePort();
    }
}
