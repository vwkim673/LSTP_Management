using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using ILKTechnologies_PLC;
using System.Net;
using System.IO;
using System.Xml;

using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.Stitching;

namespace LTSP_Management
{
    public partial class Form1 : Form
    {

        ILKTechnologies_PLC.AsyncSocket Socket_PLC;
        public Common.QueueWrapper RecevQueue = new Common.QueueWrapper();
        public bool m_blnSetsckSend = false;
        public bool SckSConnected = false;

        public void ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!m_blnSetsckSend)
                {
                    if (Socket_PLC == null)
                    {
                        Socket_PLC = new ILKTechnologies_PLC.AsyncSocket("Socket_PLC");
                        Socket_PLC.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(SendPLC_OnDisconnect);
                        Socket_PLC.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(SendPLC_OnException);
                        Socket_PLC.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(SendPLC_OnReceive);
                        Socket_PLC.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(SendPLC_SendComplete);
                        Socket_PLC.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(SendPLC_OnTimeout);
                        Socket_PLC.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(SendPLC_OnConnect);
                        Socket_PLC.RcvLengthSize = GlobalVar.Receive_Length;
                        Socket_PLC.DebugTextBox = DebugTextBox;

                        GlobalVar.m_IPEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.PLC_IP), GlobalVar.Dest_Port);
                    }

                    m_blnSetsckSend = true;
                    DebugTextBox.UpdateDebugWindow("Socket Initialization Complete ! ");
                }
                #endregion
                #region Connection Check

                if (!Socket_PLC.Connected)
                {
                    if (Socket_PLC.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            Socket_PLC.Connect(GlobalVar.m_IPEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            Socket_PLC.Reset();
                        }
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        void SendPLC_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(SendPLC_OnDisconnect), this);
                //    return;
                //}

                DebugTextBox.UpdateDebugWindow("PLC_OnDisconnect !");
                m_blnSetsckSend = false;
                Socket_PLC.Reset();
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        void SendPLC_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(SendPLC_OnException), this, Ex);
            //    return;
            //}
            if (Socket_PLC != null)
                Socket_PLC.Reset();

            DebugTextBox.UpdateDebugWindow("OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void SendPLC_SendComplete(AsyncSocket sender) { }
        void SendPLC_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("PLC_OnConnected !");
            SckSConnected = true;
        }
        void SendPLC_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(SendPLC_OnTimeout), this);
                //    return;
                //}
                Socket_PLC.Reset();
                DebugTextBox.UpdateDebugWindow("PLC Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object OnReceiveLockObj = new object();
        void SendPLC_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(OnReceiveLockObj);
                {
                    double elapsed = (DateTime.Now - GlobalVar.PLC_Last_Received).TotalMilliseconds;
                    if (elapsed > 500)
                        DebugTextBox.UpdateDebugWindow("PLC_OnReceive: Too Slow Receive: " + (DateTime.Now - GlobalVar.PLC_Last_Received).TotalMilliseconds.ToString("F1"));
                    
                    GlobalVar.PLC_Last_Received = DateTime.Now;
                    Array.Copy(DataValue1, 0, PrevDataValue1, 0, GlobalVar.Receive_Length);
                    Array.Copy(Data, 0, DataValue1, 0, GlobalVar.Receive_Length);
                    DataParse();
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(OnReceiveLockObj);
            }

        }
        void Send_data()
        {

            try
            {
                byte[] awWriteData = new byte[GlobalVar.Send_Length];
                Array.Copy(DataValue1, 100, awWriteData, 0, GlobalVar.Send_Length);

                if (Socket_PLC != null && Socket_PLC.Connected)
                {
                    double elapsed = (DateTime.Now - GlobalVar.PLC_Last_Sent).TotalMilliseconds;
                    if (elapsed > 500)
                        DebugTextBox.UpdateDebugWindow("PLC_OnReceive: Too Slow Send: " + elapsed.ToString("F1"));

                    GlobalVar.PLC_Last_Sent = DateTime.Now;
                    Socket_PLC.Send(awWriteData);
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        public ILKTechnologies_PLC.AsyncSocket Socket_Client1;
        public ILKTechnologies_PLC.AsyncSocket Socket_Client2;

        public bool bSetupsck1 = false;
        public bool bInitsck1 = false;

        public bool bSetupsck2 = false;
        public bool bInitsck2 = false;

        public bool Client1Connected = false;
        public bool Client2Connected = false;

        public ILKTechnologies_PLC.AsyncSocket FLZ_Client;
        public bool FLZ_bSetupSck = false;
        public bool FLZ_bInitSck = false;
        public bool FLZ_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket FRZ_Client;
        public bool FRZ_bSetupSck = false;
        public bool FRZ_bInitSck = false;
        public bool FRZ_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket CLZ_Client;
        public bool CLZ_bSetupSck = false;
        public bool CLZ_bInitSck = false;
        public bool CLZ_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket CRZ_Client;
        public bool CRZ_bSetupSck = false;
        public bool CRZ_bInitSck = false;
        public bool CRZ_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket RLT_Client;
        public bool RLT_bSetupSck = false;
        public bool RLT_bInitSck = false;
        public bool RLT_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket RRT_Client;
        public bool RRT_bSetupSck = false;
        public bool RRT_bInitSck = false;
        public bool RRT_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket CLODS_Client;
        public bool CLODS_bSetupSck = false;
        public bool CLODS_bInitSck = false;
        public bool CLODS_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket CPS_Client;
        public bool CPS_bSetupSck = false;
        public bool CPS_bInitSck = false;
        public bool CPS_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket ZB1_CPS_Client;
        public bool ZB1_CPS_bSetupSck = false;
        public bool ZB1_CPS_bInitSck = false;
        public bool ZB1_CPS_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket ZB2_CPS_Client;
        public bool ZB2_CPS_bSetupSck = false;
        public bool ZB2_CPS_bInitSck = false;
        public bool ZB2_CPS_Connected = false;

        public ILKTechnologies_PLC.AsyncSocket ZB3_CPS_Client;
        public bool ZB3_CPS_bSetupSck = false;
        public bool ZB3_CPS_bInitSck = false;
        public bool ZB3_CPS_Connected = false;


        #region Front Left - ZedX Socket Connection

        public bool FLZ_bInitSend = false;
        public void FLZ_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!FLZ_bSetupSck)
                {
                    if (FLZ_Client == null)
                    {
                        FLZ_Client = new ILKTechnologies_PLC.AsyncSocket("FLZ_Client");
                        FLZ_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(FLZ_OnDisconnect);
                        FLZ_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(FLZ_OnException);
                        FLZ_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(FLZ_OnReceive);
                        FLZ_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(FLZ_SendComplete);
                        FLZ_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(FLZ_OnTimeout);
                        FLZ_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(FLZ_OnConnect);
                        FLZ_Client.RcvLengthSize = GlobalVar.FLZ_RECVLEN;
                        FLZ_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.FLZ_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.FLZ_ip), GlobalVar.FLZ_port);
                    }

                    FLZ_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("FLZ Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!FLZ_Client.Connected)
                {
                    if (FLZ_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            DebugTextBox.UpdateDebugWindow("FLZ Connecting to: " + GlobalVar.FLZ_ip.ToString() + " , " + GlobalVar.FLZ_port.ToString());
                            FLZ_Client.Connect(GlobalVar.FLZ_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("FLZ Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            FLZ_bInitSck = false;
                            FLZ_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!FLZ_bInitSend)
                    {
                        var data = new byte[GlobalVar.FLZ_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;
                        
                        FLZ_DataSend(MakeCommand(data, ref (GlobalVar.FLZ_sVar)));

                        DebugTextBox.UpdateDebugWindow("FLZ Initial Socket send done");
                        FLZ_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("FLZ Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void FLZ_OnDisconnect(ILKTechnologies_PLC.AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(FLZ_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("FLZ_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                FLZ_Connected = false;
                FLZ_Client.Reset();

                FLZ_bInitSck = false;
                FLZ_bInitSend = false;

                GlobalVar.FLZ_LastCommand = "INIT";
                GlobalVar.FLZ_sVar = default;
                GlobalVar.FLZ_sVar.location = "FRONT_LEFT";
                //GlobalVar.FLZ_sVar.Reset();
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("FLZ OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                FLZ_Connected = false;
                FLZ_Client.Reset();

                FLZ_bInitSck = false;
                FLZ_bInitSend = false;

                GlobalVar.FLZ_LastCommand = "INIT";
                GlobalVar.FLZ_sVar = default;
                GlobalVar.FLZ_sVar.location = "FRONT_LEFT";
                //GlobalVar.FLZ_sVar.Reset();
            }
        }
        void FLZ_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(FLZ_OnException), Ex);
            //    return;
            //}
            if (FLZ_Client != null)
                FLZ_Client.Reset();

            FLZ_Connected = false;
            //CR_Client.Reset();

            FLZ_bInitSck = false;
            FLZ_bSetupSck = false;
            FLZ_bInitSend = false;

            GlobalVar.FLZ_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("FLZ INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("FLZ OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void FLZ_SendComplete(AsyncSocket sender) { }
        void FLZ_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("FLZ_OnConnected !");

        }
        void FLZ_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(FLZ_OnTimeout), this);
                //    return;
                //}

                FLZ_Client.Reset();
                DebugTextBox.UpdateDebugWindow("FLZ Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("FLZ OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object FLZ_OnReceiveLockObj = new object();
        void FLZ_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(FLZ_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("FLZ_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.FLZ_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.FLZ_RECVLEN);
               
                    ParseCommand(currentData, ref(GlobalVar.FLZ_sVar));
               
                    GlobalVar.FLZ_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref (GlobalVar.FLZ_sVar));

                    //send echo here.
                    FLZ_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[FLZ] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(FLZ_OnReceiveLockObj);
            }
        }
        public bool FLZ_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (FLZ_Client != null && FLZ_Client.Connected)
                {
                    FLZ_Client.Send(data);
                    GlobalVar.FLZ_Data_Send_Time = DateTime.Now;
                    GlobalVar.FLZ_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("FLZ Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("FLZ Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }

        public void FLZ_Disconnect()
        {
            try
            {
                DebugTextBox.UpdateDebugWindow("Disconnecting FLZ Client from server!");
                if (FLZ_Client.Connected) FLZ_Client.Disconnect();
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in FLZ disconnect: " + ex.Message.ToString());
            }
        }

        #endregion

        #region Front Right - ZedX Socket Connection

        public bool FRZ_bInitSend = false;
        public void FRZ_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!FRZ_bSetupSck)
                {
                    if (FRZ_Client == null)
                    {
                        FRZ_Client = new ILKTechnologies_PLC.AsyncSocket("FRZ_Client");
                        FRZ_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(FRZ_OnDisconnect);
                        FRZ_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(FRZ_OnException);
                        FRZ_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(FRZ_OnReceive);
                        FRZ_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(FRZ_SendComplete);
                        FRZ_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(FRZ_OnTimeout);
                        FRZ_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(FRZ_OnConnect);
                        FRZ_Client.RcvLengthSize = GlobalVar.FRZ_RECVLEN;
                        FRZ_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.FRZ_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.FRZ_ip), GlobalVar.FRZ_port);
                    }

                    FRZ_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("FRZ Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!FRZ_Client.Connected)
                {
                    if (FRZ_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            DebugTextBox.UpdateDebugWindow("FRZ Connecting to: " + GlobalVar.FRZ_ip.ToString() + " , " + GlobalVar.FRZ_port.ToString());
                            FRZ_Client.Connect(GlobalVar.FRZ_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("FRZ Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            FRZ_bInitSck = false;
                            FRZ_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!FRZ_bInitSend)
                    {
                        var data = new byte[GlobalVar.FRZ_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        FRZ_DataSend(MakeCommand(data, ref (GlobalVar.FRZ_sVar)));

                        DebugTextBox.UpdateDebugWindow("FRZ Initial Socket send done");
                        FRZ_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("FRZ Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void FRZ_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(FRZ_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("FRZ_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                FRZ_Connected = false;
                FRZ_Client.Reset();

                FRZ_bInitSck = false;
                FRZ_bInitSend = false;

                GlobalVar.FRZ_LastCommand = "INIT";
                GlobalVar.FRZ_sVar = default;
                GlobalVar.FRZ_sVar.location = "FRONT_RIGHT";
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("FRZ OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                FRZ_Connected = false;
                FRZ_Client.Reset();

                FRZ_bInitSck = false;
                FRZ_bInitSend = false;

                GlobalVar.FRZ_LastCommand = "INIT";
                GlobalVar.FRZ_sVar = default;
                GlobalVar.FRZ_sVar.location = "FRONT_RIGHT";
            }
        }
        void FRZ_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(FRZ_OnException), Ex);
            //    return;
            //}
            if (FRZ_Client != null)
                FRZ_Client.Reset();

            FRZ_Connected = false;
            //CR_Client.Reset();

            FRZ_bInitSck = false;
            FRZ_bSetupSck = false;
            FRZ_bInitSend = false;

            GlobalVar.FRZ_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("FRZ INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("FRZ OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void FRZ_SendComplete(AsyncSocket sender) { }
        void FRZ_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("FRZ_OnConnected !");

        }
        void FRZ_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(FRZ_OnTimeout), this);
                //    return;
                //}

                FRZ_Client.Reset();
                DebugTextBox.UpdateDebugWindow("FRZ Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("FRZ OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object FRZ_OnReceiveLockObj = new object();
        void FRZ_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(FRZ_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("FRZ_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.FRZ_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.FRZ_RECVLEN);

                    ParseCommand(currentData, ref (GlobalVar.FRZ_sVar));

                    GlobalVar.FRZ_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref (GlobalVar.FRZ_sVar));

                    //send echo here.
                    FRZ_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[FRZ] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(FRZ_OnReceiveLockObj);
            }
        }
        public bool FRZ_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (FRZ_Client != null && FRZ_Client.Connected)
                {
                    FRZ_Client.Send(data);
                    GlobalVar.FRZ_Data_Send_Time = DateTime.Now;
                    GlobalVar.FRZ_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("FRZ Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("FRZ Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }

        public void FRZ_Disconnect()
        {
            try
            {
                DebugTextBox.UpdateDebugWindow("Disconnecting FRZ Client from server!");
                if (FRZ_Client.Connected) FRZ_Client.Disconnect();
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in FRZ disconnect: " + ex.Message.ToString());
            }
        }
        #endregion

        #region Center Left - ZedX Socket Connection

        public bool CLZ_bInitSend = false;
        public void CLZ_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!CLZ_bSetupSck)
                {
                    if (CLZ_Client == null)
                    {
                        CLZ_Client = new ILKTechnologies_PLC.AsyncSocket("CLZ_Client");
                        CLZ_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(CLZ_OnDisconnect);
                        CLZ_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(CLZ_OnException);
                        CLZ_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(CLZ_OnReceive);
                        CLZ_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(CLZ_SendComplete);
                        CLZ_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(CLZ_OnTimeout);
                        CLZ_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(CLZ_OnConnect);
                        CLZ_Client.RcvLengthSize = GlobalVar.CLZ_RECVLEN;
                        CLZ_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.CLZ_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.CLZ_ip), GlobalVar.CLZ_port);
                    }

                    CLZ_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("CLZ Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!CLZ_Client.Connected)
                {
                    if (CLZ_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            DebugTextBox.UpdateDebugWindow("CLZ Connecting to: " + GlobalVar.CLZ_ip.ToString() + " , " + GlobalVar.CLZ_port.ToString());
                            CLZ_Client.Connect(GlobalVar.CLZ_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("CLZ Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            CLZ_bInitSck = false;
                            CLZ_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!CLZ_bInitSend)
                    {
                        var data = new byte[GlobalVar.CLZ_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        CLZ_DataSend(MakeCommand(data, ref (GlobalVar.CLZ_sVar)));

                        DebugTextBox.UpdateDebugWindow("CLZ Initial Socket send done");
                        CLZ_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CLZ Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void CLZ_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(CLZ_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("CLZ_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                CLZ_Connected = false;
                CLZ_Client.Reset();

                CLZ_bInitSck = false;
                CLZ_bInitSend = false;

                GlobalVar.CLZ_LastCommand = "INIT";
                GlobalVar.CLZ_sVar = default;
                GlobalVar.CLZ_sVar.location = "CENTER_LEFT";
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CLZ OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                CLZ_Connected = false;
                CLZ_Client.Reset();

                CLZ_bInitSck = false;
                CLZ_bInitSend = false;

                GlobalVar.CLZ_LastCommand = "INIT";
                GlobalVar.CLZ_sVar = default;
                GlobalVar.CLZ_sVar.location = "CENTER_LEFT";
            }
        }
        void CLZ_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(CLZ_OnException), Ex);
            //    return;
            //}
            if (CLZ_Client != null)
                CLZ_Client.Reset();

            CLZ_Connected = false;
            //CR_Client.Reset();

            CLZ_bInitSck = false;
            CLZ_bSetupSck = false;
            CLZ_bInitSend = false;

            GlobalVar.CLZ_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("CLZ INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("CLZ OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void CLZ_SendComplete(AsyncSocket sender) { }
        void CLZ_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("CLZ_OnConnected !");

        }
        void CLZ_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(CLZ_OnTimeout), this);
                //    return;
                //}

                CLZ_Client.Reset();
                DebugTextBox.UpdateDebugWindow("CLZ Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CLZ OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object CLZ_OnReceiveLockObj = new object();
        void CLZ_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(CLZ_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("CLZ_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.CLZ_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.CLZ_RECVLEN);

                    ParseCommand(currentData, ref (GlobalVar.CLZ_sVar));

                    GlobalVar.CLZ_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref (GlobalVar.CLZ_sVar));

                    //send echo here.
                    CLZ_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[CLZ] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(CLZ_OnReceiveLockObj);
            }
        }
        public bool CLZ_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (CLZ_Client != null && CLZ_Client.Connected)
                {
                    CLZ_Client.Send(data);
                    GlobalVar.CLZ_Data_Send_Time = DateTime.Now;
                    GlobalVar.CLZ_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("CLZ Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CLZ Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }
        public void CLZ_Disconnect()
        {
            try
            {
                DebugTextBox.UpdateDebugWindow("Disconnecting CLZ Client from server!");
                if (CLZ_Client.Connected) CLZ_Client.Disconnect();
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in CLZ disconnect: " + ex.Message.ToString());
            }
        }
        #endregion

        #region Center Right - ZedX Socket Connection

        public bool CRZ_bInitSend = false;
        public void CRZ_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!CRZ_bSetupSck)
                {
                    if (CRZ_Client == null)
                    {
                        CRZ_Client = new ILKTechnologies_PLC.AsyncSocket("CRZ_Client");
                        CRZ_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(CRZ_OnDisconnect);
                        CRZ_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(CRZ_OnException);
                        CRZ_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(CRZ_OnReceive);
                        CRZ_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(CRZ_SendComplete);
                        CRZ_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(CRZ_OnTimeout);
                        CRZ_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(CRZ_OnConnect);
                        CRZ_Client.RcvLengthSize = GlobalVar.CRZ_RECVLEN;
                        CRZ_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.CRZ_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.CRZ_ip), GlobalVar.CRZ_port);
                    }

                    CRZ_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("CRZ Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!CRZ_Client.Connected)
                {
                    if (CRZ_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            DebugTextBox.UpdateDebugWindow("CRZ Connecting to: " + GlobalVar.CRZ_ip.ToString() + " , " + GlobalVar.CRZ_port.ToString());
                            CRZ_Client.Connect(GlobalVar.CRZ_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("CRZ Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            CRZ_bInitSck = false;
                            CRZ_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!CRZ_bInitSend)
                    {
                        var data = new byte[GlobalVar.CRZ_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        CRZ_DataSend(MakeCommand(data, ref (GlobalVar.CRZ_sVar)));

                        DebugTextBox.UpdateDebugWindow("CRZ Initial Socket send done");
                        CRZ_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CRZ Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void CRZ_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(CRZ_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("CRZ_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                CRZ_Connected = false;
                CRZ_Client.Reset();

                CRZ_bInitSck = false;
                CRZ_bInitSend = false;

                GlobalVar.CRZ_LastCommand = "INIT";
                GlobalVar.CRZ_sVar = default;
                GlobalVar.CRZ_sVar.location = "CENTER_RIGHT";
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CRZ OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                CRZ_Connected = false;
                CRZ_Client.Reset();

                CRZ_bInitSck = false;
                CRZ_bInitSend = false;

                GlobalVar.CRZ_LastCommand = "INIT";
                GlobalVar.CRZ_sVar = default;
                GlobalVar.CRZ_sVar.location = "CENTER_RIGHT";
            }
        }
        void CRZ_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(CRZ_OnException), this, Ex);
            //    return;
            //}
            if (CRZ_Client != null)
                CRZ_Client.Reset();

            CRZ_Connected = false;
            //CR_Client.Reset();

            CRZ_bInitSck = false;
            CRZ_bSetupSck = false;
            CRZ_bInitSend = false;

            GlobalVar.CRZ_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("CRZ INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("CRZ OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void CRZ_SendComplete(AsyncSocket sender) { }
        void CRZ_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("CRZ_OnConnected !");

        }
        void CRZ_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(CRZ_OnTimeout), this);
                //    return;
                //}

                CRZ_Client.Reset();
                DebugTextBox.UpdateDebugWindow("CRZ Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CRZ OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object CRZ_OnReceiveLockObj = new object();
        void CRZ_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(CRZ_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("CRZ_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.CRZ_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.CRZ_RECVLEN);

                    ParseCommand(currentData, ref (GlobalVar.CRZ_sVar));

                    GlobalVar.CRZ_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref (GlobalVar.CRZ_sVar));

                    //send echo here.
                    CRZ_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[CRZ] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(CRZ_OnReceiveLockObj);
            }
        }
        public bool CRZ_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (CRZ_Client != null && CRZ_Client.Connected)
                {
                    CRZ_Client.Send(data);
                    GlobalVar.CRZ_Data_Send_Time = DateTime.Now;
                    GlobalVar.CRZ_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("CRZ Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CRZ Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }
        public void CRZ_Disconnect()
        {
            try
            {
                DebugTextBox.UpdateDebugWindow("Disconnecting CRZ Client from server!");
                if (CRZ_Client.Connected) CRZ_Client.Disconnect();
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in CRZ disconnect: " + ex.Message.ToString());
            }
        }
        #endregion

        #region Rear Left - Tmini Socket Connection

        public bool RLT_bInitSend = false;
        public void RLT_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!RLT_bSetupSck)
                {
                    if (RLT_Client == null)
                    {
                        RLT_Client = new ILKTechnologies_PLC.AsyncSocket("RLT_Client");
                        RLT_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(RLT_OnDisconnect);
                        RLT_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(RLT_OnException);
                        RLT_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(RLT_OnReceive);
                        RLT_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(RLT_SendComplete);
                        RLT_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(RLT_OnTimeout);
                        RLT_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(RLT_OnConnect);
                        RLT_Client.RcvLengthSize = GlobalVar.RLT_RECVLEN;
                        RLT_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.RLT_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.RLT_ip), GlobalVar.RLT_port);
                    }

                    RLT_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("RLT Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!RLT_Client.Connected)
                {
                    if (RLT_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            RLT_Client.Connect(GlobalVar.RLT_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("RLT Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            RLT_bInitSck = false;
                            RLT_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!RLT_bInitSend)
                    {
                        var data = new byte[GlobalVar.RLT_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        RLT_DataSend(MakeCommand(data, ref (GlobalVar.RLT_sVar)));

                        DebugTextBox.UpdateDebugWindow("RLT Initial Socket send done");
                        RLT_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("RLT Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void RLT_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(RLT_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("RLT_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                RLT_Connected = false;
                RLT_Client.Reset();

                RLT_bInitSck = false;
                RLT_bInitSend = false;

                GlobalVar.RLT_LastCommand = "INIT";
                GlobalVar.RLT_sVar = default;
                GlobalVar.RLT_sVar.location = "REAR_LEFT";

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("RLT OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                RLT_Connected = false;
                RLT_Client.Reset();

                RLT_bInitSck = false;
                RLT_bInitSend = false;

                GlobalVar.RLT_LastCommand = "INIT";
                GlobalVar.RLT_sVar = default;
                GlobalVar.RLT_sVar.location = "REAR_LEFT";
            }
        }
        void RLT_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(RLT_OnException), this, Ex);
            //    return;
            //}
            if (RLT_Client != null)
                RLT_Client.Reset();

            RLT_Connected = false;
            //CR_Client.Reset();

            RLT_bInitSck = false;
            RLT_bSetupSck = false;
            RLT_bInitSend = false;

            GlobalVar.RLT_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("RLT INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("RLT OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void RLT_SendComplete(AsyncSocket sender) { }
        void RLT_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("RLT_OnConnected !");

        }
        void RLT_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(RLT_OnTimeout), this);
                //    return;
                //}

                RLT_Client.Reset();
                DebugTextBox.UpdateDebugWindow("RLT Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("RLT OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object RLT_OnReceiveLockObj = new object();
        void RLT_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(RLT_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("RLT_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.RLT_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.RLT_RECVLEN);

                    ParseCommand(currentData, ref (GlobalVar.RLT_sVar));

                    GlobalVar.RLT_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref (GlobalVar.RLT_sVar));

                    //send echo here.
                    RLT_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[RLT] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(RLT_OnReceiveLockObj);
            }
        }
        public bool RLT_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (RLT_Client != null && RLT_Client.Connected)
                {
                    RLT_Client.Send(data);
                    GlobalVar.RLT_Data_Send_Time = DateTime.Now;
                    GlobalVar.RLT_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("RLT Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("RLT Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }
        #endregion

        #region Rear Right - ZedX Socket Connection

        public bool RRT_bInitSend = false;
        public void RRT_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!RRT_bSetupSck)
                {
                    if (RRT_Client == null)
                    {
                        RRT_Client = new ILKTechnologies_PLC.AsyncSocket("RRT_Client");
                        RRT_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(RRT_OnDisconnect);
                        RRT_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(RRT_OnException);
                        RRT_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(RRT_OnReceive);
                        RRT_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(RRT_SendComplete);
                        RRT_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(RRT_OnTimeout);
                        RRT_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(RRT_OnConnect);
                        RRT_Client.RcvLengthSize = GlobalVar.RRT_RECVLEN;
                        RRT_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.RRT_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.RRT_ip), GlobalVar.RRT_port);
                    }

                    RRT_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("RRT Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!RRT_Client.Connected)
                {
                    if (RRT_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            RRT_Client.Connect(GlobalVar.RRT_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("RRT Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            RRT_bInitSck = false;
                            RRT_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!RRT_bInitSend)
                    {
                        var data = new byte[GlobalVar.RRT_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        RRT_DataSend(MakeCommand(data, ref (GlobalVar.RRT_sVar)));

                        DebugTextBox.UpdateDebugWindow("RRT Initial Socket send done");
                        RRT_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("RRT Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void RRT_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(RRT_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("RRT_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                RRT_Connected = false;
                RRT_Client.Reset();

                RRT_bInitSck = false;
                RRT_bInitSend = false;

                GlobalVar.RRT_LastCommand = "INIT";
                GlobalVar.RRT_sVar = default;
                GlobalVar.RRT_sVar.location = "REAR_RIGHT";

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("RRT OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                RRT_Connected = false;
                RRT_Client.Reset();

                RRT_bInitSck = false;
                RRT_bInitSend = false;

                GlobalVar.RRT_LastCommand = "INIT";
                GlobalVar.RRT_sVar = default;
                GlobalVar.RRT_sVar.location = "REAR_RIGHT";
            }
        }
        void RRT_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(RRT_OnException), this, Ex);
            //    return;
            //}
            if (RRT_Client != null)
                RRT_Client.Reset();

            RRT_Connected = false;
            //CR_Client.Reset();

            RRT_bInitSck = false;
            RRT_bSetupSck = false;
            RRT_bInitSend = false;

            GlobalVar.RRT_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("RRT INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("RRT OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void RRT_SendComplete(AsyncSocket sender) { }
        void RRT_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("RRT_OnConnected !");

        }
        void RRT_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(RRT_OnTimeout), this);
                //    return;
                //}

                RRT_Client.Reset();
                DebugTextBox.UpdateDebugWindow("RRT Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("RRT OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object RRT_OnReceiveLockObj = new object();
        void RRT_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(RRT_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("RRT_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.RRT_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.RRT_RECVLEN);

                    ParseCommand(currentData, ref (GlobalVar.RRT_sVar));

                    GlobalVar.RRT_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref (GlobalVar.RRT_sVar));

                    //send echo here.
                    RRT_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[RRT] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(RRT_OnReceiveLockObj);
            }
        }
        public bool RRT_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (RRT_Client != null && RRT_Client.Connected)
                {
                    RRT_Client.Send(data);
                    GlobalVar.RRT_Data_Send_Time = DateTime.Now;
                    GlobalVar.RRT_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("RRT Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("RRT Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }
        #endregion

        #region CLODS Application Socket Connection

        public bool CLODS_bInitSend = false;
        public void CLODS_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!CLODS_bSetupSck)
                {
                    if (CLODS_Client == null)
                    {
                        CLODS_Client = new ILKTechnologies_PLC.AsyncSocket("CLODS_Client");
                        CLODS_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(CLODS_OnDisconnect);
                        CLODS_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(CLODS_OnException);
                        CLODS_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(CLODS_OnReceive);
                        CLODS_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(CLODS_SendComplete);
                        CLODS_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(CLODS_OnTimeout);
                        CLODS_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(CLODS_OnConnect);
                        CLODS_Client.RcvLengthSize = GlobalVar.CLODS_RECVLEN;
                        CLODS_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.CLODS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.CLODS_ip), GlobalVar.CLODS_port);
                    }

                    CLODS_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("CLODS Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!CLODS_Client.Connected)
                {
                    if (CLODS_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            CLODS_Client.Connect(GlobalVar.CLODS_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("CLODS Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            CLODS_bInitSck = false;
                            CLODS_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!CLODS_bInitSend)
                    {
                        var data = new byte[GlobalVar.CLODS_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        CLODS_DataSend(MakeCommand_CLODS(data));

                        DebugTextBox.UpdateDebugWindow("CLODS Initial Socket send done");
                        CLODS_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CLODS Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void CLODS_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(CLODS_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("CLODS_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                CLODS_Connected = false;
                CLODS_Client.Reset();

                CLODS_bInitSck = false;
                CLODS_bInitSend = false;

                GlobalVar.CLODS_LastCommand = "INIT";

                GlobalVar.CLODS_sVar = default;
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CLODS OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                CLODS_Connected = false;
                CLODS_Client.Reset();

                CLODS_bInitSck = false;
                CLODS_bInitSend = false;

                GlobalVar.CLODS_LastCommand = "INIT";
            }
        }
        void CLODS_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(CLODS_OnException), this, Ex);
            //    return;
            //}
            if (CLODS_Client != null)
                CLODS_Client.Reset();

            CLODS_Connected = false;
            //CR_Client.Reset();

            CLODS_bInitSck = false;
            CLODS_bSetupSck = false;
            CLODS_bInitSend = false;

            GlobalVar.CLODS_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("CLODS INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("CLODS OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void CLODS_SendComplete(AsyncSocket sender) { }
        void CLODS_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("CLODS_OnConnected !");

        }
        void CLODS_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(CLODS_OnTimeout), this);
                //    return;
                //}

                CLODS_Client.Reset();
                DebugTextBox.UpdateDebugWindow("CLODS Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CLODS OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object CLODS_OnReceiveLockObj = new object();
        void CLODS_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(CLODS_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("CLODS_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.CLODS_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.CLODS_RECVLEN);

                    ParseCommand_CLODS(currentData);

                    GlobalVar.CLODS_Data_Received = true;

                    var sendData = MakeCommand_CLODS(currentData);

                    //send echo here.
                    CLODS_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[CLODS] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(CLODS_OnReceiveLockObj);
            }
        }
        public bool CLODS_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (CLODS_Client != null && CLODS_Client.Connected)
                {
                    CLODS_Client.Send(data);
                    GlobalVar.CLODS_Data_Send_Time = DateTime.Now;
                    GlobalVar.CLODS_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("CLODS Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CLODS Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }

        public void CLODS_Disconnect()
        {
            try
            {
                DebugTextBox.UpdateDebugWindow("Disconnecting CLODS Client from server!");
                if (CLODS_Client.Connected) CLODS_Client.Disconnect();
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in CLODS disconnect: " + ex.Message.ToString());
            }
        }
        #endregion

        #region CPS Application Socket Connection

        public bool CPS_bInitSend = false;
        public void CPS_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!CPS_bSetupSck)
                {
                    if (CPS_Client == null)
                    {
                        CPS_Client = new ILKTechnologies_PLC.AsyncSocket("CPS_Client");
                        CPS_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(CPS_OnDisconnect);
                        CPS_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(CPS_OnException);
                        CPS_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(CPS_OnReceive);
                        CPS_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(CPS_SendComplete);
                        CPS_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(CPS_OnTimeout);
                        CPS_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(CPS_OnConnect);
                        CPS_Client.RcvLengthSize = GlobalVar.CPS_RECVLEN;
                        CPS_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.CPS_ip), GlobalVar.CPS_port);
                    }

                    CPS_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("CPS Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!CPS_Client.Connected)
                {
                    if (CPS_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            CPS_Client.Connect(GlobalVar.CPS_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("CPS Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            CPS_bInitSck = false;
                            CPS_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!CPS_bInitSend)
                    {
                        var data = new byte[GlobalVar.CPS_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        CPS_DataSend(MakeCommand_CPS(data));

                        DebugTextBox.UpdateDebugWindow("CPS Initial Socket send done");
                        CPS_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CPS Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void CPS_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(CPS_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("CPS_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                CPS_Connected = false;
                CPS_Client.Reset();

                CPS_bInitSck = false;
                CPS_bInitSend = false;

                GlobalVar.CPS_LastCommand = "INIT";

                GlobalVar.CPS_sVar = default;


                //reset.
                Array.Clear(GlobalVar.CPS_Lane_Enable, 0, GlobalVar.CPS_Lane_Enable.Length);
                Array.Clear(GlobalVar.CPS_Lane_Enabled, 0, GlobalVar.CPS_Lane_Enabled.Length);
                Array.Clear(GlobalVar.CPS_Lane_RD, 0, GlobalVar.CPS_Lane_RD.Length);
                Array.Clear(GlobalVar.CPS_Lane_Fault, 0, GlobalVar.CPS_Lane_Fault.Length);
                Array.Clear(GlobalVar.CPS_Lane_Completed, 0, GlobalVar.CPS_Lane_Completed.Length);
                Array.Clear(GlobalVar.CPS_Lane_Reset, 0, GlobalVar.CPS_Lane_Reset.Length);
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CPS OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                CPS_Connected = false;
                CPS_Client.Reset();

                CPS_bInitSck = false;
                CPS_bInitSend = false;

                GlobalVar.CPS_LastCommand = "INIT";

                //reset.
                Array.Clear(GlobalVar.CPS_Lane_Enable, 0, GlobalVar.CPS_Lane_Enable.Length);
                Array.Clear(GlobalVar.CPS_Lane_Enabled, 0, GlobalVar.CPS_Lane_Enabled.Length);
                Array.Clear(GlobalVar.CPS_Lane_RD, 0, GlobalVar.CPS_Lane_RD.Length);
                Array.Clear(GlobalVar.CPS_Lane_Fault, 0, GlobalVar.CPS_Lane_Fault.Length);
            }
        }
        void CPS_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(CPS_OnException), this, Ex);
            //    return;
            //}
            if (CPS_Client != null)
                CPS_Client.Reset();

            CPS_Connected = false;
            //CR_Client.Reset();

            CPS_bInitSck = false;
            CPS_bSetupSck = false;
            CPS_bInitSend = false;

            GlobalVar.CPS_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("CPS INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("CPS OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void CPS_SendComplete(AsyncSocket sender) { }
        void CPS_OnConnect(AsyncSocket sender)
        {
            DebugTextBox.UpdateDebugWindow("CPS_OnConnected !");

        }
        void CPS_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(CPS_OnTimeout), this);
                //    return;
                //}

                CPS_Client.Reset();
                DebugTextBox.UpdateDebugWindow("CPS Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CPS OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object CPS_OnReceiveLockObj = new object();
        void CPS_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(CPS_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("CPS_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.CPS_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.CPS_RECVLEN);

                    ParseCommand_CPS(currentData);

                    GlobalVar.CPS_Data_Received = true;

                    var sendData = MakeCommand_CPS(currentData);

                    //send echo here.
                    CPS_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[CPS] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(CPS_OnReceiveLockObj);
            }
        }
        public bool CPS_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (CPS_Client != null && CPS_Client.Connected)
                {
                    CPS_Client.Send(data);
                    GlobalVar.CPS_Data_Send_Time = DateTime.Now;
                    GlobalVar.CPS_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("CPS Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("CPS Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }

        public void CPS_Disconnect()
        {
            try
            {
                DebugTextBox.UpdateDebugWindow("Disconnecting CPS Client from server!");
                if (CPS_Client.Connected) CPS_Client.Disconnect();
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in CPS disconnect: " + ex.Message.ToString());
            }
        }
        #endregion

        #region ZB1_CPS Application Socket Connection

        public bool ZB1_CPS_bInitSend = false;
        public void ZB1_CPS_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!ZB1_CPS_bSetupSck)
                {
                    if (ZB1_CPS_Client == null)
                    {
                        ZB1_CPS_Client = new ILKTechnologies_PLC.AsyncSocket("ZB1_CPS_Client");
                        ZB1_CPS_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(ZB1_CPS_OnDisconnect);
                        ZB1_CPS_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(ZB1_CPS_OnException);
                        ZB1_CPS_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(ZB1_CPS_OnReceive);
                        ZB1_CPS_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(ZB1_CPS_SendComplete);
                        ZB1_CPS_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(ZB1_CPS_OnTimeout);
                        ZB1_CPS_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(ZB1_CPS_OnConnect);
                        ZB1_CPS_Client.RcvLengthSize = GlobalVar.ZB1_CPS_RECVLEN;
                        ZB1_CPS_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.ZB1_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB1_CPS_ip), GlobalVar.ZB1_CPS_port);
                    }

                    ZB1_CPS_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("ZB1_CPS Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!ZB1_CPS_Client.Connected)
                {
                    if (ZB1_CPS_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            ZB1_CPS_Client.Connect(GlobalVar.ZB1_CPS_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("ZB1_CPS Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            ZB1_CPS_bInitSck = false;
                            ZB1_CPS_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!ZB1_CPS_bInitSend)
                    {
                        var data = new byte[GlobalVar.ZB1_CPS_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        ZB1_CPS_DataSend(MakeCommand(data, ref GlobalVar.ZB1_CPS_sVar));

                        DebugTextBox.UpdateDebugWindow("ZB1_CPS Initial Socket send done");
                        ZB1_CPS_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB1_CPS Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void ZB1_CPS_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(ZB1_CPS_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("ZB1_CPS_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                ZB1_CPS_Connected = false;
                ZB1_CPS_Client.Reset();

                ZB1_CPS_bInitSck = false;
                ZB1_CPS_bInitSend = false;

                //For next connection.
                if (GlobalVar.ZB1_CPS_ZB_Num != GlobalVar.ZB1_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB1_CPS_sVar.Reset();

                    GlobalVar.ZB1_CPS_ZB_Num = GlobalVar.ZB1_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB1_CPS_sVar.zedboxNum = GlobalVar.ZB1_CPS_ZB_Num;

                    GlobalVar.ZB1_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB1_CPS_ZB_Num - 1];
                    GlobalVar.ZB1_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB1_CPS_ip), GlobalVar.ZB1_CPS_port);

                    if (GlobalVar.ZB1_CPS_ZB_Num == 1)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB1_CPS_ZB_Num == 2)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB1_CPS_ZB_Num == 3)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB1_CPS new ZB: " + GlobalVar.ZB1_CPS_ZB_Num.ToString());
                }
                else DebugTextBox.UpdateDebugWindow("ZB1_CPS disconnected but no changing of zedbox. current zb: " + GlobalVar.ZB1_CPS_ZB_Num.ToString());

                GlobalVar.ZB1_CPS_LastCommand = "INIT";
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB1_CPS OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                ZB1_CPS_Connected = false;
                ZB1_CPS_Client.Reset();

                ZB1_CPS_bInitSck = false;
                ZB1_CPS_bInitSend = false;

                //For next connection.
                if (GlobalVar.ZB1_CPS_ZB_Num != GlobalVar.ZB1_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB1_CPS_sVar.Reset();

                    GlobalVar.ZB1_CPS_ZB_Num = GlobalVar.ZB1_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB1_CPS_sVar.zedboxNum = GlobalVar.ZB1_CPS_ZB_Num;

                    GlobalVar.ZB1_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB1_CPS_ZB_Num - 1];
                    GlobalVar.ZB1_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB1_CPS_ip), GlobalVar.ZB1_CPS_port);

                    if (GlobalVar.ZB1_CPS_ZB_Num == 1)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB1_CPS_ZB_Num == 2)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB1_CPS_ZB_Num == 3)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB1_CPS new ZB: " + GlobalVar.ZB1_CPS_ZB_Num.ToString());
                }
                else DebugTextBox.UpdateDebugWindow("ZB1_CPS disconnected but no changing of zedbox. current zb: " + GlobalVar.ZB1_CPS_ZB_Num.ToString());

                GlobalVar.ZB1_CPS_LastCommand = "INIT";
            }
        }
        void ZB1_CPS_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(ZB1_CPS_OnException), this, Ex);
            //    return;
            //}
            if (ZB1_CPS_Client != null)
                ZB1_CPS_Client.Reset();

            ZB1_CPS_Connected = false;
            //CR_Client.Reset();

            ZB1_CPS_bInitSck = false;
            ZB1_CPS_bSetupSck = false;
            ZB1_CPS_bInitSend = false;

            GlobalVar.ZB1_CPS_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("ZB1_CPS INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("ZB1_CPS OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void ZB1_CPS_SendComplete(AsyncSocket sender) { }
        void ZB1_CPS_OnConnect(AsyncSocket sender )
        {
            GlobalVar.ZB1_CPS_Disconnect_Signal = false;
            DebugTextBox.UpdateDebugWindow("ZB1_CPS_OnConnected !");
        }
        void ZB1_CPS_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(ZB1_CPS_OnTimeout), this);
                //    return;
                //}

                ZB1_CPS_Client.Reset();
                DebugTextBox.UpdateDebugWindow("ZB1_CPS Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB1_CPS OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object ZB1_CPS_OnReceiveLockObj = new object();
        void ZB1_CPS_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(ZB1_CPS_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("ZB1_CPS_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.ZB1_CPS_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.ZB1_CPS_RECVLEN);

                    ParseCommand(currentData, ref GlobalVar.ZB1_CPS_sVar);

                    GlobalVar.ZB1_CPS_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref GlobalVar.ZB1_CPS_sVar);

                    //send echo here.
                    ZB1_CPS_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[ZB1_CPS] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(ZB1_CPS_OnReceiveLockObj);
            }
        }
        public bool ZB1_CPS_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (ZB1_CPS_Client != null && ZB1_CPS_Client.Connected)
                {
                    ZB1_CPS_Client.Send(data);
                    GlobalVar.ZB1_CPS_Data_Send_Time = DateTime.Now;
                    GlobalVar.ZB1_CPS_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("ZB1_CPS Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB1_CPS Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }

        public void ZB1_CPS_Disconnect()
        {
            try
            {
                GlobalVar.ZB1_CPS_Disconnect_Signal = true;
                DebugTextBox.UpdateDebugWindow("Disconnecting ZB1_CPS Client from server!");
                if (ZB1_CPS_Client.Connected) ZB1_CPS_Client.Disconnect(); 
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in ZB1_CPS disconnect: " + ex.Message.ToString());
            }
        }
        public void ZB1_CPS_Init_Settings()
        {
            {
                //For next connection.
                if (GlobalVar.ZB1_CPS_ZB_Num != GlobalVar.ZB1_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB1_CPS_sVar.Reset();

                    GlobalVar.ZB1_CPS_ZB_Num = GlobalVar.ZB1_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB1_CPS_sVar.zedboxNum = GlobalVar.ZB1_CPS_ZB_Num;

                    GlobalVar.ZB1_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB1_CPS_ZB_Num - 1];
                    GlobalVar.ZB1_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB1_CPS_ip), GlobalVar.ZB1_CPS_port);

                    if (GlobalVar.ZB1_CPS_ZB_Num == 1)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB1_CPS_ZB_Num == 2)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB1_CPS_ZB_Num == 3)
                    {
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB1_CPS new ZB: " + GlobalVar.ZB1_CPS_ZB_Num.ToString());
                }
            }
        }
        #endregion

        #region ZB2_CPS Application Socket Connection

        public bool ZB2_CPS_bInitSend = false;
        public void ZB2_CPS_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!ZB2_CPS_bSetupSck)
                {
                    if (ZB2_CPS_Client == null)
                    {
                        ZB2_CPS_Client = new ILKTechnologies_PLC.AsyncSocket("ZB2_CPS_Client");
                        ZB2_CPS_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(ZB2_CPS_OnDisconnect);
                        ZB2_CPS_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(ZB2_CPS_OnException);
                        ZB2_CPS_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(ZB2_CPS_OnReceive);
                        ZB2_CPS_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(ZB2_CPS_SendComplete);
                        ZB2_CPS_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(ZB2_CPS_OnTimeout);
                        ZB2_CPS_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(ZB2_CPS_OnConnect);
                        ZB2_CPS_Client.RcvLengthSize = GlobalVar.ZB2_CPS_RECVLEN;
                        ZB2_CPS_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.ZB2_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB2_CPS_ip), GlobalVar.ZB2_CPS_port);
                    }

                    ZB2_CPS_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("ZB2_CPS Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!ZB2_CPS_Client.Connected)
                {
                    if (ZB2_CPS_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            ZB2_CPS_Client.Connect(GlobalVar.ZB2_CPS_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("ZB2_CPS Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            ZB2_CPS_bInitSck = false;
                            ZB2_CPS_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!ZB2_CPS_bInitSend)
                    {
                        var data = new byte[GlobalVar.ZB2_CPS_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        ZB2_CPS_DataSend(MakeCommand(data, ref GlobalVar.ZB2_CPS_sVar));

                        DebugTextBox.UpdateDebugWindow("ZB2_CPS Initial Socket send done");
                        ZB2_CPS_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB2_CPS Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void ZB2_CPS_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(ZB2_CPS_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("ZB2_CPS_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                ZB2_CPS_Connected = false;
                ZB2_CPS_Client.Reset();

                ZB2_CPS_bInitSck = false;
                ZB2_CPS_bInitSend = false;

                //GlobalVar.ZB2_CPS_sVar = default;
                GlobalVar.ZB2_CPS_sVar.location = "FRONT_CPS2";

                //For next connection.
                if (GlobalVar.ZB2_CPS_ZB_Num != GlobalVar.ZB2_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB2_CPS_sVar.Reset();

                    GlobalVar.ZB2_CPS_ZB_Num = GlobalVar.ZB2_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB2_CPS_sVar.zedboxNum = GlobalVar.ZB2_CPS_ZB_Num;

                    GlobalVar.ZB2_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB2_CPS_ZB_Num - 1];
                    GlobalVar.ZB2_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB2_CPS_ip), GlobalVar.ZB2_CPS_port);

                    if (GlobalVar.ZB2_CPS_ZB_Num == 3)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB2_CPS_ZB_Num == 4)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB2_CPS_ZB_Num == 5)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB2_CPS new ZB: " + GlobalVar.ZB2_CPS_ZB_Num.ToString());
                }
                else DebugTextBox.UpdateDebugWindow("ZB2_CPS disconnected but no changing of zedbox. current zb: " + GlobalVar.ZB2_CPS_ZB_Num.ToString());

                GlobalVar.ZB2_CPS_LastCommand = "INIT";
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB2_CPS OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                ZB2_CPS_Connected = false;
                ZB2_CPS_Client.Reset();

                ZB2_CPS_bInitSck = false;
                ZB2_CPS_bInitSend = false;

                //GlobalVar.ZB2_CPS_sVar = default;
                GlobalVar.ZB2_CPS_sVar.location = "FRONT_CPS2";

                //For next connection.
                if (GlobalVar.ZB2_CPS_ZB_Num != GlobalVar.ZB2_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB2_CPS_sVar.Reset();

                    GlobalVar.ZB2_CPS_ZB_Num = GlobalVar.ZB2_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB2_CPS_sVar.zedboxNum = GlobalVar.ZB2_CPS_ZB_Num;

                    GlobalVar.ZB2_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB2_CPS_ZB_Num - 1];
                    GlobalVar.ZB2_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB2_CPS_ip), GlobalVar.ZB2_CPS_port);

                    if (GlobalVar.ZB2_CPS_ZB_Num == 3)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB2_CPS_ZB_Num == 4)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB2_CPS_ZB_Num == 5)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB2_CPS new ZB: " + GlobalVar.ZB2_CPS_ZB_Num.ToString());
                }
                else DebugTextBox.UpdateDebugWindow("ZB2_CPS disconnected but no changing of zedbox. current zb: " + GlobalVar.ZB2_CPS_ZB_Num.ToString());

                GlobalVar.ZB2_CPS_LastCommand = "INIT";
            }
        }
        void ZB2_CPS_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(ZB2_CPS_OnException), this, Ex);
            //    return;
            //}
            if (ZB2_CPS_Client != null)
                ZB2_CPS_Client.Reset();

            ZB2_CPS_Connected = false;
            //CR_Client.Reset();

            ZB2_CPS_bInitSck = false;
            ZB2_CPS_bSetupSck = false;
            ZB2_CPS_bInitSend = false;

            GlobalVar.ZB2_CPS_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("ZB2_CPS INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("ZB2_CPS OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void ZB2_CPS_SendComplete(AsyncSocket sender) { }
        void ZB2_CPS_OnConnect(AsyncSocket sender)
        {
            GlobalVar.ZB2_CPS_Disconnect_Signal = false;
            DebugTextBox.UpdateDebugWindow("ZB2_CPS_OnConnected !");
        }
        void ZB2_CPS_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(ZB2_CPS_OnTimeout), this);
                //    return;
                //}

                ZB2_CPS_Client.Reset();
                DebugTextBox.UpdateDebugWindow("ZB2_CPS Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB2_CPS OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object ZB2_CPS_OnReceiveLockObj = new object();
        void ZB2_CPS_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(ZB2_CPS_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("ZB2_CPS_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.ZB2_CPS_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.ZB2_CPS_RECVLEN);

                    ParseCommand(currentData, ref GlobalVar.ZB2_CPS_sVar);

                    GlobalVar.ZB2_CPS_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref GlobalVar.ZB2_CPS_sVar);

                    //send echo here.
                    ZB2_CPS_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[ZB2_CPS] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(ZB2_CPS_OnReceiveLockObj);
            }
        }
        public bool ZB2_CPS_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (ZB2_CPS_Client != null && ZB2_CPS_Client.Connected)
                {
                    ZB2_CPS_Client.Send(data);
                    GlobalVar.ZB2_CPS_Data_Send_Time = DateTime.Now;
                    GlobalVar.ZB2_CPS_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("ZB2_CPS Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB2_CPS Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }
        public void ZB2_CPS_Disconnect()
        {
            try
            {
                GlobalVar.ZB2_CPS_Disconnect_Signal = true;
                DebugTextBox.UpdateDebugWindow("Disconnecting ZB2_CPS Client from server!");
                if (ZB2_CPS_Client.Connected) ZB2_CPS_Client.Disconnect(); 
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in ZB2_CPS disconnect: " + ex.Message.ToString());
            }
        }
        public void ZB2_CPS_Init_Settings()
        {
            {
                //For next connection.
                if (GlobalVar.ZB2_CPS_ZB_Num != GlobalVar.ZB2_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB2_CPS_sVar.Reset();

                    GlobalVar.ZB2_CPS_ZB_Num = GlobalVar.ZB2_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB2_CPS_sVar.zedboxNum = GlobalVar.ZB2_CPS_ZB_Num;

                    GlobalVar.ZB2_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB2_CPS_ZB_Num - 1];
                    GlobalVar.ZB2_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB2_CPS_ip), GlobalVar.ZB2_CPS_port);

                    if (GlobalVar.ZB2_CPS_ZB_Num == 3)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB2_CPS_ZB_Num == 4)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB2_CPS_ZB_Num == 5)
                    {
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB2_CPS new ZB: " + GlobalVar.ZB2_CPS_ZB_Num.ToString());
                }
            }
        }
        #endregion

        #region ZB3_CPS Application Socket Connection

        public bool ZB3_CPS_bInitSend = false;
        public void ZB3_CPS_ConnectionCheck()
        {
            try
            {
                #region Socket Initialization

                if (!ZB3_CPS_bSetupSck)
                {
                    if (ZB3_CPS_Client == null)
                    {
                        ZB3_CPS_Client = new ILKTechnologies_PLC.AsyncSocket("ZB3_CPS_Client");
                        ZB3_CPS_Client.OnDisconnect += new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(ZB3_CPS_OnDisconnect);
                        ZB3_CPS_Client.OnException += new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(ZB3_CPS_OnException);
                        ZB3_CPS_Client.OnReceive += new ILKTechnologies_PLC.AsyncSocket.OnReceiveEvent(ZB3_CPS_OnReceive);
                        ZB3_CPS_Client.OnSendComplete += new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(ZB3_CPS_SendComplete);
                        ZB3_CPS_Client.OnTimeout += new ILKTechnologies_PLC.AsyncSocket.OnTimeoutEvent(ZB3_CPS_OnTimeout);
                        ZB3_CPS_Client.OnConnect += new ILKTechnologies_PLC.AsyncSocket.OnConnectEvent(ZB3_CPS_OnConnect);
                        ZB3_CPS_Client.RcvLengthSize = GlobalVar.ZB3_CPS_RECVLEN;
                        ZB3_CPS_Client.DebugTextBox = DebugTextBox;

                        GlobalVar.ZB3_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB3_CPS_ip), GlobalVar.ZB3_CPS_port);
                    }

                    ZB3_CPS_bSetupSck = true;
                    DebugTextBox.UpdateDebugWindow("ZB3_CPS Socket Initialization Complete ! ");

                    //Form1.CoreRunCommand();
                }
                #endregion
                #region Connection Check

                if (!ZB3_CPS_Client.Connected)
                {
                    if (ZB3_CPS_Client.Connecting)
                    {
                    }
                    else
                    {
                        try
                        {
                            ZB3_CPS_Client.Connect(GlobalVar.ZB3_CPS_ipEndPoint);
                        }
                        catch (Exception ex)
                        {
                            DebugTextBox.UpdateDebugWindow("ZB3_CPS Socket Connecting Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                            ZB3_CPS_bInitSck = false;
                            ZB3_CPS_Client.Reset();
                        }
                    }
                }
                else
                {
                    if (!ZB3_CPS_bInitSend)
                    {
                        var data = new byte[GlobalVar.ZB3_CPS_SENDLEN];
                        data[18] = 12;
                        data[19] = 13;
                        data[20] = 14;

                        ZB3_CPS_DataSend(MakeCommand(data, ref GlobalVar.ZB3_CPS_sVar));

                        DebugTextBox.UpdateDebugWindow("ZB3_CPS Initial Socket send done");
                        ZB3_CPS_bInitSend = true;
                    }
                }
                #endregion
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB3_CPS Socket Check Error : " + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }
        public void ZB3_CPS_OnDisconnect(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnDisconnectEvent(ZB3_CPS_OnDisconnect), this);
                //    return;
                //}
                DebugTextBox.UpdateDebugWindow("ZB3_CPS_OnDisconnect !");
                //20211022 HSK
                //bSetupsck = false;
                ZB3_CPS_Connected = false;
                ZB3_CPS_Client.Reset();

                //GlobalVar.ZB3_CPS_sVar = default;               
                GlobalVar.ZB3_CPS_sVar.location = "FRONT_CPS3";

                ZB3_CPS_bInitSck = false;
                ZB3_CPS_bInitSend = false;

                //For next connection.
                if (GlobalVar.ZB3_CPS_ZB_Num != GlobalVar.ZB3_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB3_CPS_sVar.Reset();

                    GlobalVar.ZB3_CPS_ZB_Num = GlobalVar.ZB3_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB3_CPS_sVar.zedboxNum = GlobalVar.ZB3_CPS_ZB_Num;

                    GlobalVar.ZB3_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB3_CPS_ZB_Num - 1];
                    GlobalVar.ZB3_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB3_CPS_ip), GlobalVar.ZB3_CPS_port);

                    if (GlobalVar.ZB3_CPS_ZB_Num == 5)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB3_CPS_ZB_Num == 6)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB3_CPS_ZB_Num == 7)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB3_CPS new ZB: " + GlobalVar.ZB3_CPS_ZB_Num.ToString());
                }
                else DebugTextBox.UpdateDebugWindow("ZB3_CPS disconnected but no changing of zedbox. current zb: " + GlobalVar.ZB3_CPS_ZB_Num.ToString());

                GlobalVar.ZB3_CPS_LastCommand = "INIT";
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB3_CPS OnDisconnect Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
                ZB3_CPS_Connected = false;
                ZB3_CPS_Client.Reset();

                //GlobalVar.ZB3_CPS_sVar = default;
                GlobalVar.ZB3_CPS_sVar.location = "FRONT_CPS3";

                ZB3_CPS_bInitSck = false;
                ZB3_CPS_bInitSend = false;

                //For next connection.
                if (GlobalVar.ZB3_CPS_ZB_Num != GlobalVar.ZB3_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB3_CPS_sVar.Reset();

                    GlobalVar.ZB3_CPS_ZB_Num = GlobalVar.ZB3_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB3_CPS_sVar.zedboxNum = GlobalVar.ZB3_CPS_ZB_Num;

                    GlobalVar.ZB3_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB3_CPS_ZB_Num - 1];
                    GlobalVar.ZB3_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB3_CPS_ip), GlobalVar.ZB3_CPS_port);

                    if (GlobalVar.ZB3_CPS_ZB_Num == 5)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB3_CPS_ZB_Num == 6)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB3_CPS_ZB_Num == 7)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB3_CPS new ZB: " + GlobalVar.ZB3_CPS_ZB_Num.ToString());
                }
                else DebugTextBox.UpdateDebugWindow("ZB3_CPS disconnected but no changing of zedbox. current zb: " + GlobalVar.ZB3_CPS_ZB_Num.ToString());

                GlobalVar.ZB3_CPS_LastCommand = "INIT";
            }
        }
        void ZB3_CPS_OnException(AsyncSocket sender, Exception Ex)
        {
            //if (InvokeRequired)
            //{
            //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnExceptionEvent(ZB3_CPS_OnException), this, Ex);
            //    return;
            //}
            if (ZB3_CPS_Client != null)
                ZB3_CPS_Client.Reset();

            ZB3_CPS_Connected = false;
            //CR_Client.Reset();

            ZB3_CPS_bInitSck = false;
            ZB3_CPS_bSetupSck = false;
            ZB3_CPS_bInitSend = false;

            GlobalVar.ZB3_CPS_LastCommand = "INIT";

            DebugTextBox.UpdateDebugWindow("ZB3_CPS INIT reset in exception");

            DebugTextBox.UpdateDebugWindow("ZB3_CPS OnDisconnect Exception:" + Ex.StackTrace.ToString() + "\r\n" + Ex.Message + "\r\n" + Ex.Source.ToString());
        }
        void ZB3_CPS_SendComplete(AsyncSocket sender) { }
        void ZB3_CPS_OnConnect(AsyncSocket sender)
        {
            GlobalVar.ZB3_CPS_Disconnect_Signal = false;
            DebugTextBox.UpdateDebugWindow("ZB3_CPS_OnConnected !");
        }
        void ZB3_CPS_OnTimeout(AsyncSocket sender)
        {
            try
            {
                //if (InvokeRequired)
                //{
                //    Invoke(new ILKTechnologies_PLC.AsyncSocket.OnSendCompleteEvent(ZB3_CPS_OnTimeout), this);
                //    return;
                //}

                ZB3_CPS_Client.Reset();
                DebugTextBox.UpdateDebugWindow("ZB3_CPS Socket Timeout Fault!");
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB3_CPS OnTimeout Exception:" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
        }

        private object ZB3_CPS_OnReceiveLockObj = new object();
        void ZB3_CPS_OnReceive(AsyncSocket sender, byte[] Data)
        {
            try
            {
                System.Threading.Monitor.Enter(ZB3_CPS_OnReceiveLockObj);
                {
                    //DebugTextBox.UpdateDebugWindow("ZB3_CPS_OnReceive: " + Data.Length.ToString());
                    var currentData = new byte[GlobalVar.ZB3_CPS_RECVLEN];
                    Array.Copy(Data, 0, currentData, 0, GlobalVar.ZB3_CPS_RECVLEN);

                    ParseCommand(currentData, ref GlobalVar.ZB3_CPS_sVar);

                    GlobalVar.ZB3_CPS_Data_Received = true;

                    var sendData = MakeCommand(currentData, ref GlobalVar.ZB3_CPS_sVar);

                    //send echo here.
                    ZB3_CPS_DataSend(sendData);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("[ZB3_CPS] OnReceive Exception:" + ex.StackTrace.ToString() + ":" + ex.Message + ":" + ex.Source.ToString());
            }
            finally
            {
                System.Threading.Monitor.Exit(ZB3_CPS_OnReceiveLockObj);
            }
        }
        public bool ZB3_CPS_DataSend(byte[] data)
        {
            bool result = false;
            try
            {
                if (ZB3_CPS_Client != null && ZB3_CPS_Client.Connected)
                {
                    ZB3_CPS_Client.Send(data);
                    GlobalVar.ZB3_CPS_Data_Send_Time = DateTime.Now;
                    GlobalVar.ZB3_CPS_Data_Received = false;
                    return true;
                }
                else
                {
                    DebugTextBox.UpdateDebugWindow("ZB3_CPS Socket Data Send Error : Not Connected");
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("ZB3_CPS Socket Data Send Exception :" + ex.StackTrace.ToString() + "\r\n" + ex.Message + "\r\n" + ex.Source.ToString());
            }
            return result;
        }

        public void ZB3_CPS_Disconnect()
        {
            try
            {
                GlobalVar.ZB3_CPS_Disconnect_Signal = true;
                DebugTextBox.UpdateDebugWindow("Disconnecting ZB3_CPS Client from server!");
                if (ZB3_CPS_Client.Connected) ZB3_CPS_Client.Disconnect();            
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Exception in ZB3_CPS disconnect: " + ex.Message.ToString());
            }
        }
        public void ZB3_CPS_Init_Settings()
        {
            {
                //For next connection.
                if (GlobalVar.ZB3_CPS_ZB_Num != GlobalVar.ZB3_CPS_Update_to_ZB_Num)
                {
                    GlobalVar.ZB3_CPS_sVar.Reset();

                    GlobalVar.ZB3_CPS_ZB_Num = GlobalVar.ZB3_CPS_Update_to_ZB_Num;
                    GlobalVar.ZB3_CPS_sVar.zedboxNum = GlobalVar.ZB3_CPS_ZB_Num;

                    GlobalVar.ZB3_CPS_ip = GlobalVar.jetson_ip_list[GlobalVar.ZB3_CPS_ZB_Num - 1];
                    GlobalVar.ZB3_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB3_CPS_ip), GlobalVar.ZB3_CPS_port);

                    if (GlobalVar.ZB3_CPS_ZB_Num == 5)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = false;
                    }
                    else if (GlobalVar.ZB3_CPS_ZB_Num == 6)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }
                    else if (GlobalVar.ZB3_CPS_ZB_Num == 7)
                    {
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = false;
                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;
                    }

                    DebugTextBox.UpdateDebugWindow("ZB3_CPS new ZB: " + GlobalVar.ZB3_CPS_ZB_Num.ToString());
                }
            }
        }
        #endregion

    }
}
