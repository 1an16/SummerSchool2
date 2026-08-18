using System;
using System.IO.Ports;
using System.Threading;
using UnityEngine;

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
    private int vibrationPending;
    private string pendingMessage;
    private string pendingError;

    public bool IsConnected => isConnected;


    void OnEnable()
    {
        OpenPort();
    }


    void Update()
    {
        string message = Interlocked.Exchange(ref pendingMessage, null);

        if (!string.IsNullOrEmpty(message))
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


    public bool ConsumeVibration()
    {
        return Interlocked.Exchange(ref vibrationPending, 0) == 1;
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
                Interlocked.Exchange(ref pendingMessage, message);

                if (string.Equals(
                    message,
                    "VIBRATION",
                    StringComparison.OrdinalIgnoreCase
                ))
                {
                    Interlocked.Exchange(ref vibrationPending, 1);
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
