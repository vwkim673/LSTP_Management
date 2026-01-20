//**************************************
// Name: AsyncSocket
// Description:Simplifies using asynchronous sockets in .Net - kind of resemble the old WinSock control for VB6. Using this class as a listener for multithreaded applications works GREAT! I use it in my email server (http://sourceforge.net/projects/ilkmail/). I spent a lot of time on this very small class to make it work the best it can, so if you like it, please vote for me! Also, any comments, suggestions, code fixes, etc would be VERY welcome!
// By: Jason Davis
//
//
// Inputs:None
//
// Returns:None
//
//Assumes:None
//
//Side Effects:None
//This code is copyrighted and has limited warranties.
//Please see http://www.Planet-Source-Code.com/xq/ASP/txtCodeId.5331/lngWId.10/qx/vb/scripts/ShowCode.htm
//for details.
//**************************************

/* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * *
* AsyncSocket *
* Copyright (C) 2006 ILK Technologies*
**
* This program is free software; you can redistribute it and/or modify*
* it under the terms of the GNU General Public License as published by*
* the Free Software Foundation; either version 2 of the License, or *
* (at your option) any later version.*
**
* This program is distributed in the hope that it will be useful,*
* but WITHOUT ANY WARRANTY; without even the implied warranty of *
* MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the *
* GNU General Public License for more details.*
**
* You should have received a copy of the GNU General Public License *
* along with this program; if not, write to the Free Software*
* Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA 02110-1301 USA *
* * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * * */
/* Remember the good old days of the VB Winsock control?
* Very limited, but very simple. I made great use of it
* for standard TCP/IP connections. This is my attempt to
* recreate it in .Net, with some minor changes. I use
* IO completion ports for asynchronous communication so 
* applications don't block while waiting for events.
* If an app wants blocking mode, use the TCPClient class
* in the System.Net.Sockets namespace.
*/
//Async Socket Library 1.0.0.0 for Seoho Electric 2016-02-01

using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Diagnostics;

using DebugWindowTextLogger;
using LTSP_Management;

namespace ILKTechnologies_PLC
{
    /// <summary>
    /// Handles underlying code for asynchrounous socket communications.
    /// </summary>
    public class AsyncSocket_Old : IDisposable
    {
        Socket _socket; //Socket object
        Stream _stream; //By using a base stream, we can call the same code for NetworkStream AND SslStream
        byte[] _buffer = new byte[4096];//Receive Buffer
        DateTime _lastActivity; //Holds a marker for the timeout timer
        Timer _timer;//Timeout timer
        double _timeout = 60;//Number of seconds before timeout occures
        bool _raiseTimeout = false; //Weather timeout events are triggered

        bool _onConnecting = false;
        bool _connected = false;

        //Event delegates
        public delegate void OnConnectEvent();
        public delegate void OnExceptionEvent(Exception Ex);
        public delegate void OnAcceptEvent(Socket Client);
        public delegate void OnReceiveEvent(byte[] Data);
        public delegate void OnSendCompleteEvent();
        public delegate void OnDisconnectEvent();
        public delegate void OnSecureEvent();
        public delegate void OnTimeoutEvent();
        //Events
        public event OnConnectEvent OnConnect;
        public event OnExceptionEvent OnException;
        public event OnAcceptEvent OnAccept;
        public event OnReceiveEvent OnReceive;
        public event OnSendCompleteEvent OnSendComplete;
        public event OnDisconnectEvent OnDisconnect;
        public event OnSecureEvent OnSecure;
        public event OnTimeoutEvent OnTimeout;

        //ID
        public string ID = "";

        public Common.AsyncLoggerWrapper DebugTextBox = null;

        //for PNIO Communication
        private int pvtRcvLengthSize = 0;

        //Process Variable
        private int RcvdLength = 0;
        private byte[] RcvdData = null, RcvdBufferData = null;
        private Common.PerformChecker performChecker = new Common.PerformChecker();

        public int RcvLengthSize
        {
            get { return pvtRcvLengthSize; }
            set
            {
                pvtRcvLengthSize = value;
                RcvdData = new byte[pvtRcvLengthSize];
                RcvdBufferData = new byte[pvtRcvLengthSize];
            }
        }

        public AsyncSocket_Old()
        {
            if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow("Reset in AsyncSocket " + ID);

            Reset();
        }

        public void SetSocket(Socket Connection, bool IsConnected = true)
        {
            if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow("Reset in SetSocket " + ID);

            //Setup the vars
            Reset();
            RcvdLength = 0;
            _connected = IsConnected;
            _lastActivity = DateTime.Now;
            _timer = new Timer(new TimerCallback(TimerCallback), null, 1000, 1000);
            _socket = Connection;
            //Get the stream and wait for data
            NetworkStream ns = new NetworkStream(_socket);
            _stream = (Stream)ns;
            _stream.BeginRead(_buffer, 0, _buffer.Length, new AsyncCallback(ReadCallback), null);


        }

        public AsyncSocket_Old(Socket Connection)
        {
            SetSocket(Connection);
        }
        public IPEndPoint LocalEndPoint
        {
            get { return (IPEndPoint)_socket.LocalEndPoint; }
        }
        public IPEndPoint RemoteEndPoint
        {
            get { return (IPEndPoint)_socket.RemoteEndPoint; }
        }

        public bool Connected
        {
            get { return _connected; }
            set { _connected = value; }
        }

        public bool IsBounded
        {
            get
            {
                if (_socket != null)
                {
                    return _socket.IsBound;
                }
                else
                    return false;
            }
        }

        public bool Connecting
        {
            get { return _onConnecting; }
            set { _onConnecting = value; }
        }
        /// <summary>
        /// Gets or sets the number of seconds to wait before triggering the timeout event.
        /// </summary>
        public double Timeout
        {
            get { return _timeout; }
            set { _timeout = value; }
        }
        /// <summary>
        /// Gets or sets weather the timeout event is triggered.
        /// </summary>
        public bool RaiseTimeout
        {
            get { return _raiseTimeout; }
            set { _raiseTimeout = value; }
        }
        /// <summary>
        /// Closes the socket and releases all resources
        /// 
        public Common.AsyncLoggerWrapper Debugbox
        {
            set
            { DebugTextBox = value; }
        }
        public string Socket_ID
        {
            set
            { ID = value; }
        }

        /// </summary>
        public void Dispose()
        {
            _connected = false;
            _onConnecting = false;
            try { if (_stream != null) _stream.Dispose(); }
            catch { }
            finally { _stream = null; }
            try { if (_socket != null) _socket.Close(); }
            catch { }
            finally { _socket = null; }
            try { if (_timer != null) _timer.Dispose(); }
            catch { }
            finally { _timer = null; }

            if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow("Disposed  " + ID);
        }
        /// <summary>
        /// Resets the socket and timeout timer
        /// </summary>
        public void Reset()
        {
            _connected = false;
            _onConnecting = false;
            try { if (_stream != null) _stream.Close(); }
            catch { }
            try { if (_stream != null) _stream.Dispose(); }
            catch { }
            try { if (_socket != null) _socket.Close(); }
            catch { }
            try { if (_timer != null) _timer.Dispose(); }
            catch { }
            try { _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp); }
            catch { }

            if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow("Reset " + ID);
        }
        /// <summary>
        /// Begins listening for incoming connections
        /// </summary>
        /// <param name="LocalAddress"></param>
        /// <param name="Port"></param>
        public void Listen(IPAddress LocalAddress, int Port)
        {
            try
            {
                IPEndPoint ipep = new IPEndPoint(LocalAddress, Port);
                Listen(ipep);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }

        }
        /// <summary>
        /// Begins listening for incoming connections
        /// </summary>
        /// <param name="Port">The port to listen to</param>
        public void Listen(int Port)
        {
            try
            {
                IPEndPoint ipep = new IPEndPoint(IPAddress.Any, Port);
                Listen(ipep);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }


        }
        /// <summary>
        /// Begins listening for incoming connections
        /// </summary>
        /// <param name="LocalEndpoint"></param>
        public void Listen(IPEndPoint LocalEndpoint)
        {
            try
            {
                //Set the socket to listenn and begin accepting connections
                _socket.Bind(LocalEndpoint);
                _socket.Listen((int)SocketOptionName.MaxConnections);
                _socket.BeginAccept(new AsyncCallback(AcceptCallback), null);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }


        }
        /// <summary>
        /// Begins connecting to a remote computer
        /// </summary>
        /// <param name="RemoteHost"></param>
        /// <param name="Port"></param>
        public void Connect(string RemoteHost, int Port)
        {
            try
            {
                if (_onConnecting == false && _connected == false)
                {
                    _onConnecting = true;
                    _socket.BeginConnect(RemoteHost, Port, new AsyncCallback(ConnectCallback), null);
                }
            }
            catch (Exception Ex)
            {
                _onConnecting = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }

        }
        /// <summary>
        /// Begins connecting to a remote computer
        /// </summary>
        /// <param name="RemoteEndpoint"></param>
        public void Connect(IPEndPoint RemoteEndpoint)
        {
            try
            {
                if (_onConnecting == false && _connected == false)
                {
                    _onConnecting = true;
                    _socket.BeginConnect(RemoteEndpoint, new AsyncCallback(ConnectCallback), null);
                }
            }
            catch (Exception Ex)
            {
                _onConnecting = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }
        }
        /// <summary>
        /// Begins connecting to a remote computer
        /// </summary>
        /// <param name="RemoteAddress"></param>
        /// <param name="Port"></param>
        public void Connect(IPAddress RemoteAddress, int Port)
        {
            try
            {
                if (_onConnecting == false && _connected == false)
                {
                    _onConnecting = true;
                    _socket.BeginConnect(RemoteAddress, Port, new AsyncCallback(ConnectCallback), null);
                }
            }
            catch (Exception Ex)
            {
                _onConnecting = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }

        }
        /// <summary>
        /// Begins connecting to a remote computer
        /// </summary>
        /// <param name="RemoteAddresses"></param>
        /// <param name="Port"></param>
        public void Connect(IPAddress[] RemoteAddresses, int Port)
        {
            try
            {
                if (_onConnecting == false && _connected == false)
                {
                    _onConnecting = true;
                    _socket.BeginConnect(RemoteAddresses, Port, new AsyncCallback(ConnectCallback), null);
                }
            }
            catch (Exception Ex)
            {
                _onConnecting = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }

        }
        /// <summary>
        /// Begins securing the socket using Ssl
        /// </summary>
        /// <param name="Certificate"></param>
        /// <param name="ClientCertificateRequired"></param>
        /// <param name="Protocol"></param>
        /// <param name="CheckRevocation"></param>
        public void SecureSocket(X509Certificate Certificate, bool ClientCertificateRequired, SslProtocols Protocol, bool CheckRevocation)
        {
            try
            {
                _lastActivity = DateTime.Now;
                SslStream ss = new SslStream(_stream);
                ss.BeginAuthenticateAsServer(Certificate, ClientCertificateRequired, Protocol, CheckRevocation, new AsyncCallback(AuthenticateCallback), null);

            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }
        }
        /// <summary>
        /// Sends data to the remote host
        /// </summary>
        /// <param name="Data"></param>
        public void Send(byte[] Data)
        {
            try
            {
                if (_connected)
                {
                    _lastActivity = DateTime.Now;
                    _stream.BeginWrite(Data, 0, Data.Length, new AsyncCallback(WriteCallback), null);
                }
            }
            catch (SocketException Sx)
            {
                _connected = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Sx);
            }
        }
        /// <summary>
        /// Sends data to the remote host
        /// </summary>
        /// <param name="Data"></param>
        public void Send(string Data)
        {
            try
            {
                Send(Encoding.ASCII.GetBytes(Data));
            }
            catch (SocketException Sx)
            {
                _connected = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Sx);
            }
        }
        /// <summary>
        /// Begins closing the connection
        /// </summary>
        public void Disconnect()
        {
            try
            {
                if (_onConnecting == false && _connected == true)
                {
                    _lastActivity = DateTime.Now;
                    _socket.Shutdown(SocketShutdown.Both);
                    _socket.BeginDisconnect(true, new AsyncCallback(DisconnectCallback), null);
                }
            }
            catch (SocketException Sx)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Sx);
            }
        }
        private void DisconnectCallback(IAsyncResult ar)
        {
            try
            {
                _socket.EndDisconnect(ar);
                if (OnDisconnect != null && OnDisconnect.GetInvocationList().Length > 0)
                    OnDisconnect.Invoke();
                _connected = false;

                string value = "DisConnected " + ID;
                //if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                //if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }
        }
        private void ConnectCallback(IAsyncResult ar)
        {

            _lastActivity = DateTime.Now;
            _timer = new Timer(new TimerCallback(TimerCallback), null, 1000, 1000);
            _onConnecting = false;
            try
            {
                _socket.EndConnect(ar);
                if (OnConnect != null && OnConnect.GetInvocationList().Length > 0)
                    OnConnect.Invoke();
                _connected = true;
                NetworkStream ns = new NetworkStream(_socket, true);
                _stream = (Stream)ns;
                _stream.BeginRead(_buffer, 0, _buffer.Length, new AsyncCallback(ReadCallback), null);

                string value = "Connected " + ID;
                //if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                //if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);

            }
            catch (Exception Ex)
            {
                //Exception e = new Exception("Connect Failed");
                _connected = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);

            }
        }
        private void AcceptCallback(IAsyncResult ar)
        {
            try
            {
                if (OnAccept != null && OnAccept.GetInvocationList().Length > 0 && _socket != null)
                    OnAccept.Invoke(_socket.EndAccept(ar));
                if (_socket != null) _socket.BeginAccept(new AsyncCallback(AcceptCallback), null);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);
            }
        }
        private void ReadCallback(IAsyncResult ar)
        {
            _lastActivity = DateTime.Now;
            try
            {
                int size = _stream.EndRead(ar);
                if (size > 0)
                {
                    if (pvtRcvLengthSize > 0)
                    {
                        int prevRcvdLength = RcvdLength;
                        RcvdLength += size;
                        if (RcvdLength == pvtRcvLengthSize && prevRcvdLength == 0)
                        {
                            //byte[] data = new byte[size];
                            Array.Copy(_buffer, 0, RcvdData, prevRcvdLength, size);
                            if (OnReceive != null && OnReceive.GetInvocationList().Length > 0)
                                OnReceive.Invoke(RcvdData);
                            RcvdLength = 0;
                        }
                        else if (RcvdLength == pvtRcvLengthSize && prevRcvdLength > 0)
                        {
                            //Have been summing up.
                            Array.Copy(_buffer, 0, RcvdData, RcvdLength - size, size);
                            if (OnReceive != null && OnReceive.GetInvocationList().Length > 0)
                                OnReceive.Invoke(RcvdData);
                            RcvdLength = 0;
                        }
                        else if (RcvdLength > pvtRcvLengthSize)
                        {
                            //Reset Socket

                            if (DebugTextBox != null)
                            {
                                string value = "Socket ERR:Received Length Over Fault:Length=" + RcvdLength + " :  " + ID;
                                //if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                                //if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                                DebugTextBox.UpdateDebugWindow(value);
                            }
                            RcvdLength = 0;
                            Reset();                        
                        }
                        else
                        {
                            //Sum up data until all received?
                            Array.Copy(_buffer, 0, RcvdData, RcvdLength - size, size);

                            if (RcvdLength != pvtRcvLengthSize && pvtRcvLengthSize <= 1024)
                            {
                                //Array.Copy(_buffer, 0, RcvdData, prevRcvdLength, size);
                                if (DebugTextBox != null)
                                {
                                    string value = "Socket ERR:Received Msg Length is lower than configured:Length=" + RcvdLength + " :  " + ID;
                                    // if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                                    // if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                                    DebugTextBox.UpdateDebugWindow(value);
                                }
                                RcvdLength = 0;
                                //Reset();
                            }

                            else if (RcvdLength != pvtRcvLengthSize && pvtRcvLengthSize > 1024)
                            {
                                //string value = "Socket ERR:Received Msg Length is lower than configured:Length=" + RcvdLength + " :  " + ID + " ; Waiting for more.";
                                //DebugTextBox.UpdateDebugWindow(value);
                            }
                            /*
                            //Array.Copy(_buffer, 0, RcvdData, prevRcvdLength, size);
                            if (DebugTextBox != null)
                            {
                                string value = "Socket ERR:Received Msg Length is lower than configured:Length=" + RcvdLength + " :  " + ID;
                                // if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                                // if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                                DebugTextBox.UpdateDebugWindow(value);
                            }
                            RcvdLength = 0;
                            //Reset();
                            */
                        }
                    }
                    else
                    {
                        if (size <= _buffer.Length)
                        {
                            byte[] data = new byte[size];
                            Array.Copy(_buffer, data, size);
                            if (OnReceive != null && OnReceive.GetInvocationList().Length > 0)
                                OnReceive.Invoke(data);
                        }
                    }

                    _stream.BeginRead(_buffer, 0, _buffer.Length, new AsyncCallback(ReadCallback), null);
                }
                else if (size == 0)
                {
                    if (OnDisconnect != null && OnDisconnect.GetInvocationList().Length > 0)
                        OnDisconnect.Invoke();
                    _connected = false;


                    string value = "Received size 0 in ReadCallback  " + ID;
                    if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                    if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                    if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);

                    Disconnect();
                    Dispose();
                    Reset();
                }
            }
            catch (Exception Ex)
            {
                try
                {
                    //_connected = false;
                    if (OnException != null & OnException.GetInvocationList().Length > 0)
                        OnException.Invoke(Ex);

                    string value = "Reset in ReadCallback Exception  " + ID;
                    if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                    if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                    if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);
                    Reset();
                }
                catch
                {
                    if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow("LocalEndPoint Or RemoteEndPoint are null. Exception Occurred !");
                }
            }
        }
        private void WriteCallback(IAsyncResult ar)
        {
            _lastActivity = DateTime.Now;
            try
            {
                _stream.EndWrite(ar);
                if (OnSendComplete != null && OnSendComplete.GetInvocationList().Length > 0)
                    OnSendComplete.Invoke();
            }
            catch (Exception Ex)
            {
                //_connected = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);

                string value = "Reset in WriteCallback Exception  " + ID;
                // if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                //if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);

                Reset();


            }
        }
        private void AuthenticateCallback(IAsyncResult ar)
        {
            _lastActivity = DateTime.Now;
            try
            {
                SslStream ss = (SslStream)ar.AsyncState;
                ss.EndAuthenticateAsServer(ar);
                if (OnSecure != null && OnSecure.GetInvocationList().Length > 0)
                    OnSecure.Invoke();
                _stream = (Stream)ss;
                _stream.BeginRead(_buffer, 0, _buffer.Length, new AsyncCallback(ReadCallback), null);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(Ex);

                string value = "Reset in AuthenticateCallback Exception  " + ID;
                // if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                // if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);

                Reset();


            }
        }
        private void TimerCallback(object State)
        {
            if (_lastActivity.AddSeconds(_timeout) <= DateTime.Now)
                if (_raiseTimeout)
                {
                    if (OnTimeout != null && OnTimeout.GetInvocationList().Length > 0)
                        OnTimeout.Invoke();
                    Reset();

                    string value = "Reset in TimerCallback Exception  " + ID;
                    //  if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                    //  if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                    if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);
                }
        }
    }

    public class AsyncSocket : IDisposable
    {
        Socket _socket; //Socket object
        Stream _stream; //By using a base stream, we can call the same code for NetworkStream AND SslStream
        byte[] _buffer = new byte[4096];//Receive Buffer
        //DateTime _lastActivity; //Holds a marker for the timeout timer
        Stopwatch _lastActivity = new Stopwatch();
        Timer _timer;//Timeout timer
        long _timeout = 2000;//Number of seconds before timeout occures
        bool _raiseTimeout = false; //Weather timeout events are triggered

        bool _onConnecting = false;
        bool _connected = false;

        //Event delegates
        public delegate void OnConnectEvent(AsyncSocket Sender);
        public delegate void OnExceptionEvent(AsyncSocket Sender, Exception Ex);
        //public delegate void OnAcceptEvent(AsyncSocket_PLC Sender, Socket Client);
        public delegate void OnAcceptEvent(Socket Client);
        public delegate void OnReceiveEvent(AsyncSocket Sender, byte[] Data);
        public delegate void OnSendCompleteEvent(AsyncSocket Sender);
        public delegate void OnDisconnectEvent(AsyncSocket Sender);
        public delegate void OnSecureEvent(AsyncSocket Sender);
        public delegate void OnTimeoutEvent(AsyncSocket Sender);
        //Events
        public event OnConnectEvent OnConnect;
        public event OnExceptionEvent OnException;
        public event OnAcceptEvent OnAccept;
        public event OnReceiveEvent OnReceive;
        public event OnSendCompleteEvent OnSendComplete;
        public event OnDisconnectEvent OnDisconnect;
        public event OnSecureEvent OnSecure;
        public event OnTimeoutEvent OnTimeout;

        //ID
        //public string ID = "";

        //public int myindex;
        public string myid;

        public Common.AsyncLoggerWrapper DebugTextBox = null;
        //public static TextLogger Logger = new TextLogger();

        //for PNIO Communication
        private int pvtRcvLengthSize = 0;

        //Process Variable
        private int RcvdLength = 0;
        private byte[] RcvdData = null, RcvdBufferData = null;
        private Common.PerformChecker performChecker = new Common.PerformChecker();


        public int RcvLengthSize
        {
            get { return pvtRcvLengthSize; }
            set
            {
                pvtRcvLengthSize = value;
                RcvdData = new byte[pvtRcvLengthSize];
                RcvdBufferData = new byte[pvtRcvLengthSize];
            }
        }

        public AsyncSocket(string name)
        {
            myid = "[" + name + "]";
            _lastActivity.Start();

            Reset();
        }

        public void SetSocket(Socket Connection, bool IsConnected = true)
        {
            //Logger.SaveLog(myid + " Reset in SetSocket");
            if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow("Reset in SetSocket " + myid);

            //Setup the vars
            Reset();
            RcvdLength = 0;
            _connected = IsConnected;
            //_lastActivity = DateTime.Now;
            _lastActivity.Restart();
            _timer = new Timer(new TimerCallback(TimerCallback), null, 1000, 1000);
            _socket = Connection;
            //Get the stream and wait for data
            NetworkStream ns = new NetworkStream(_socket);
            _stream = (Stream)ns;
            _stream.BeginRead(_buffer, 0, _buffer.Length, new AsyncCallback(ReadCallback), null);
        }

        public AsyncSocket(string name, Socket Connection)
        {
            myid = "[" + name + "]";
            SetSocket(Connection);
        }

        //public AsyncSocket_PLC(Socket Connection)
        //{
        //    SetSocket(Connection);
        //}
        public IPEndPoint LocalEndPoint
        {
            get { return (IPEndPoint)_socket.LocalEndPoint; }
        }
        public IPEndPoint RemoteEndPoint
        {
            get { return (IPEndPoint)_socket.RemoteEndPoint; }
        }

        public bool Connected
        {
            get { return _connected; }
            set { _connected = value; }
        }

        public bool IsBounded
        {
            get
            {
                if (_socket != null)
                {
                    return _socket.IsBound;
                }
                else
                    return false;
            }
        }

        public bool Connecting
        {
            get { return _onConnecting; }
        }
        public long Timeout
        {
            get { return _timeout; }
            set { _timeout = value; }
        }
        public bool RaiseTimeout
        {
            get { return _raiseTimeout; }
            set { _raiseTimeout = value; }
        }
        //public TextLogger DebugLogger
        //{
        //    set { Logger = value; }
        //}
        //public string Socket_ID
        //{
        //    set { ID = value; }
        //}

        public void Dispose()
        {
            _connected = false;
            _onConnecting = false;
            try { if (_stream != null) _stream.Dispose(); }
            catch { }
            finally { _stream = null; }
            try { if (_socket != null) _socket.Close(); }
            catch { }
            finally { _socket = null; }
            try { if (_timer != null) _timer.Dispose(); }
            catch { }
            finally { _timer = null; }

            //DebugTextBox.UpdateDebugWindow(myid + " Disposed");
        }
        public void Reset()
        {
            _connected = false;
            _onConnecting = false;
            try { if (_stream != null) _stream.Close(); }
            catch { }
            try { if (_stream != null) _stream.Dispose(); }
            catch { }
            try { if (_socket != null) _socket.Close(); }
            catch { }
            try { if (_timer != null) _timer.Dispose(); }
            catch { }
            try { _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp); }
            catch { }

            //DebugTextBox.UpdateDebugWindow(myid + " Reset");
        }
        public void Listen(IPAddress LocalAddress, int Port)
        {
            try
            {
                IPEndPoint ipep = new IPEndPoint(LocalAddress, Port);
                Listen(ipep);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        public void Listen(int Port)
        {
            try
            {
                IPEndPoint ipep = new IPEndPoint(IPAddress.Any, Port);
                Listen(ipep);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        public void Listen(IPEndPoint LocalEndpoint)
        {
            try
            {
                //Set the socket to listenn and begin accepting connections
                _socket.Bind(LocalEndpoint);
                _socket.Listen((int)SocketOptionName.MaxConnections);
                _socket.BeginAccept(new AsyncCallback(AcceptCallback), null);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        public void Connect(string RemoteHost, int Port)
        {
            try
            {
                if (_onConnecting == false && _connected == false)
                {
                    _onConnecting = true;
                    _socket.BeginConnect(RemoteHost, Port, new AsyncCallback(ConnectCallback), null);
                }
            }
            catch (Exception Ex)
            {
                _onConnecting = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        public void Connect(IPEndPoint RemoteEndpoint)
        {
            try
            {
                if (_onConnecting == false && _connected == false)
                {
                    _onConnecting = true;
                    _socket.BeginConnect(RemoteEndpoint, new AsyncCallback(ConnectCallback), null);
                }
            }
            catch (Exception Ex)
            {
                _onConnecting = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        public void Connect(IPAddress RemoteAddress, int Port)
        {
            try
            {
                if (_onConnecting == false && _connected == false)
                {
                    _onConnecting = true;
                    _socket.BeginConnect(RemoteAddress, Port, new AsyncCallback(ConnectCallback), null);
                }
            }
            catch (Exception Ex)
            {
                _onConnecting = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        public void Connect(IPAddress[] RemoteAddresses, int Port)
        {
            try
            {
                if (_onConnecting == false && _connected == false)
                {
                    _onConnecting = true;
                    _socket.BeginConnect(RemoteAddresses, Port, new AsyncCallback(ConnectCallback), null);
                }
            }
            catch (Exception Ex)
            {
                _onConnecting = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        public void SecureSocket(X509Certificate Certificate, bool ClientCertificateRequired, SslProtocols Protocol, bool CheckRevocation)
        {
            try
            {
                //_lastActivity = DateTime.Now;
                _lastActivity.Restart();
                SslStream ss = new SslStream(_stream);
                ss.BeginAuthenticateAsServer(Certificate, ClientCertificateRequired, Protocol, CheckRevocation, new AsyncCallback(AuthenticateCallback), null);

            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        public void Send(byte[] Data)
        {
            try
            {
                if (_connected)
                {
                    //_lastActivity = DateTime.Now;
                    _lastActivity.Restart();
                    _stream.BeginWrite(Data, 0, Data.Length, new AsyncCallback(WriteCallback), null);

                    //DebugTextBox.UpdateDebugWindow("PLC[["+myid + "] stream.BeginWrite");


                }
            }
            catch (SocketException Sx)
            {
                _connected = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Sx);
            }
        }
        public void Send(string Data)
        {
            try
            {
                Send(Encoding.ASCII.GetBytes(Data));
            }
            catch (SocketException Sx)
            {
                _connected = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Sx);
            }
        }
        public void Disconnect()
        {
            try
            {
                if (_onConnecting == false && _connected == true)
                {
                    //_lastActivity = DateTime.Now;
                    _lastActivity.Restart();
                    _socket.Shutdown(SocketShutdown.Both);
                    _socket.BeginDisconnect(true, new AsyncCallback(DisconnectCallback), null);
                }
            }
            catch (SocketException Sx)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Sx);
            }
        }
        private void DisconnectCallback(IAsyncResult ar)
        {
            try
            {
                _socket.EndDisconnect(ar);
                if (OnDisconnect != null && OnDisconnect.GetInvocationList().Length > 0)
                    OnDisconnect.Invoke(this);
                _connected = false;

                string value = myid + " DisConnected";
                if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                //Logger.SaveLog(value);
                if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        private void ConnectCallback(IAsyncResult ar)
        {
            //_lastActivity = DateTime.Now;
            RcvdLength = 0;
            _lastActivity.Restart();
            _timer = new Timer(new TimerCallback(TimerCallback), null, 1000, 1000);
            _onConnecting = false;
            try
            {
                _socket.EndConnect(ar);
                if (OnConnect != null && OnConnect.GetInvocationList().Length > 0)
                    OnConnect.Invoke(this);
                _connected = true;
                NetworkStream ns = new NetworkStream(_socket, true);
                _stream = (Stream)ns;
                _stream.BeginRead(_buffer, 0, _buffer.Length, new AsyncCallback(ReadCallback), null);

                string value = myid + " Connected";
                if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                //Logger.SaveLog(value);
                if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);
            }
            catch (Exception Ex)
            {
                //Exception e = new Exception("Connect Failed");
                _connected = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }
        private void AcceptCallback(IAsyncResult ar)
        {
            try
            {
                if (OnAccept != null && OnAccept.GetInvocationList().Length > 0)
                    OnAccept.Invoke(_socket.EndAccept(ar));
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
            try
            {
                _socket.BeginAccept(new AsyncCallback(AcceptCallback), null);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);
            }
        }

        private void ReadCallback(IAsyncResult ar)
        {
            _lastActivity.Restart();// = DateTime.Now;
            try
            {
                int size = _stream.EndRead(ar);
                if (size > 0)
                {
                    int copyLength, srcPointer, setRemain, setCount;
                    bool dataReady = false;

                    int prevRcvdLength = RcvdLength;
                    RcvdLength += size;

                    if (RcvdLength == pvtRcvLengthSize)
                    {
                        Buffer.BlockCopy(_buffer, 0, RcvdBufferData, prevRcvdLength, size);
                        //Set Final Data
                        Buffer.BlockCopy(RcvdBufferData, 0, RcvdData, 0, pvtRcvLengthSize);
                        dataReady = true;

                        RcvdLength = 0;
                    }
                    else if (RcvdLength > pvtRcvLengthSize)
                    {
                        string value = "";
                        if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                        if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                        value += "c/a/mx/mi=" + performChecker.CurrentTsec + "/" + performChecker.AverageSec + "/" + performChecker.MaxTimeSec + "/" + performChecker.MinTimeSec;

                        //if (Logger != null) Logger.SaveLog("[TRACE][SOCK]Rcv Len Over=" + size + "; Sum = " + RcvdLength + "; " + myid + ";" + value);
                        if (DebugTextBox != null)
                        {
                            DebugTextBox.UpdateDebugWindow("[TRACE][SOCK]Rcv Len Over=" + size + "; Sum = " + RcvdLength + "; " + myid + ";" + value);
                        }

                        srcPointer = 0;
                        setCount = RcvdLength / pvtRcvLengthSize;
                        setRemain = RcvdLength % pvtRcvLengthSize;
                        copyLength = pvtRcvLengthSize - prevRcvdLength;
                        Buffer.BlockCopy(_buffer, srcPointer, RcvdBufferData, prevRcvdLength, copyLength);
                        srcPointer = copyLength;

                        for (int i = 2; i <= setCount; i++)
                        {
                            Buffer.BlockCopy(_buffer, srcPointer, RcvdBufferData, 0, pvtRcvLengthSize);
                            srcPointer += pvtRcvLengthSize;
                        }
                        //Only Last fullset data Set
                        //Set Final Data
                        Buffer.BlockCopy(RcvdBufferData, 0, RcvdData, 0, pvtRcvLengthSize);
                        dataReady = true;

                        //Copy Remain Buffer
                        if (setRemain > 0)
                        {
                            Buffer.BlockCopy(_buffer, srcPointer, RcvdBufferData, 0, setRemain);
                            RcvdLength = setRemain;
                        }
                        else
                        {
                            RcvdLength = 0;
                        }

                        //if (Logger != null) Logger.SaveLog("[TRACE][SOCK]Rcv Len Over Processed! Set=" +
                        //    setCount + ";Remain=" + setRemain + "; " + myid);
                        if (DebugTextBox != null)
                        {
                            DebugTextBox.UpdateDebugWindow("[TRACE][SOCK]Rcv Len Over Processed! Set=" +
                                setCount + ";Remain=" + setRemain + "; " + myid);
                        }
                    }
                    else
                    {
                        Buffer.BlockCopy(_buffer, 0, RcvdBufferData, prevRcvdLength, size);

                        string value = "";
                        if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                        if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                        value += "c/a/mx/mi=" + performChecker.CurrentTsec + "/" + performChecker.AverageSec + "/" + performChecker.MaxTimeSec + "/" + performChecker.MinTimeSec;
                        if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow("[TRACE]Rcv Msg is splited:Len=" + size + ";Sum=" + RcvdLength + ";" + myid + ";" + value);
                        //RcvdLength = 0;
                        //Reset();
                    }

                    if (dataReady)
                    {
                        performChecker.StopTimer();
                        performChecker.StartTimer();
                        if (OnReceive != null && OnReceive.GetInvocationList().Length > 0)
                            OnReceive.Invoke(this, RcvdData);
                    }

                    _stream.BeginRead(_buffer, 0, _buffer.Length, new AsyncCallback(ReadCallback), null);
                }
                else if (size == 0)
                {
                    if (OnDisconnect != null && OnDisconnect.GetInvocationList().Length > 0)
                        OnDisconnect.Invoke(this);
                    _connected = false;


                    string value = myid + " Received size 0 in ReadCallback";
                    //if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                    //if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                    if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);

                    Disconnect();
                    Dispose();
                    Reset();
                }
            }
            catch (Exception Ex)
            {
                try
                {
                    //_connected = false;
                    if (OnException != null & OnException.GetInvocationList().Length > 0)
                        OnException.Invoke(this, Ex);

                    string value = myid + " Reset in ReadCallback Exception";
                    if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                    if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                    if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);
                    Reset();
                }
                catch
                {
                    if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow("LocalEndPoint Or RemoteEndPoint are null. Exception Occurred !");
                }
            }
        }


        private void WriteCallback(IAsyncResult ar)
        {
            //_lastActivity = DateTime.Now;
            _lastActivity.Restart();
            try
            {
                if (_stream != null)
                {
                    _stream.EndWrite(ar);
                    if (OnSendComplete != null && OnSendComplete.GetInvocationList().Length > 0)
                        OnSendComplete.Invoke(this);
                }
            }
            catch (Exception Ex)
            {
                //_connected = false;
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);

                string value = myid + " Reset in WriteCallback Exception";
                if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);

                Reset();


            }
        }
        private void AuthenticateCallback(IAsyncResult ar)
        {
            //_lastActivity = DateTime.Now;
            _lastActivity.Restart();
            try
            {
                SslStream ss = (SslStream)ar.AsyncState;
                ss.EndAuthenticateAsServer(ar);
                if (OnSecure != null && OnSecure.GetInvocationList().Length > 0)
                    OnSecure.Invoke(this);
                _stream = (Stream)ss;
                _stream.BeginRead(_buffer, 0, _buffer.Length, new AsyncCallback(ReadCallback), null);
            }
            catch (Exception Ex)
            {
                if (OnException != null && OnException.GetInvocationList().Length > 0)
                    OnException.Invoke(this, Ex);

                string value = myid + " Reset in AuthenticateCallback Exception";
                if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                if(DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);

                Reset();


            }
        }
        private void TimerCallback(object State)
        {
            //if (_lastActivity.AddSeconds(_timeout) <= DateTime.Now)
            if (_lastActivity.ElapsedMilliseconds >= _timeout)
            {
                _lastActivity.Restart();
                if (_raiseTimeout)
                {
                    if (OnTimeout != null && OnTimeout.GetInvocationList().Length > 0)
                        OnTimeout.Invoke(this);
                    Reset();

                    string value = myid + " Reset in TimerCallback Exception";
                    if (_socket.LocalEndPoint != null) { value += ", LocalEndPoint : " + _socket.LocalEndPoint.ToString(); }
                    if (_socket.RemoteEndPoint != null) { value += ", RemoteEndPoint : " + _socket.RemoteEndPoint.ToString(); }
                    if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(value);
                }
            }
        }
    }

}
