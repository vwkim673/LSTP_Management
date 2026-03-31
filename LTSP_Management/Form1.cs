using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using DebugWindowTextLogger;
using System.IO;
using System.Xml;

using System.Collections;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;

using System.Net;
using System.Net.Sockets;
using System.Net.Http;

using Emgu.CV;
using Emgu.CV.Structure;
using System.Runtime.InteropServices.ComTypes;
using System.Reflection;

namespace LTSP_Management
{
    public partial class Form1 : Form
    {
        public static DebugText DebugTextBoxOrg = new DebugText();
        public TextLogger DebugLogger = new TextLogger();
        public static Common.AsyncLoggerWrapper DebugTextBox = null;

        private formSetup setupForm;

        // IO List
        private DataListViewer IOListViewer;
        public static Hashtable IOList = new Hashtable();
        public string BasicQuery = "SELECT * FROM IOList";
        public Stopwatch performChecker = new Stopwatch();
        static public byte[] DataValue1 = new byte[250];
        static public byte[] PrevDataValue1 = new byte[250];

        delegate void delegate_Time();

        public string formatString = "yyyyMMdd_HHmmss_fff";
        public string formatString2 = "yyyy-MM-dd HH:mm:ss";
        public string formatString3 = "yyyyMMdd";

        public System.Timers.Timer Display_Timer = new System.Timers.Timer();
        public System.Timers.Timer Event_Timer = new System.Timers.Timer();

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            var Ver_info = "" + Assembly.GetExecutingAssembly().GetName().Version;
            this.Text += "  " + Ver_info;

            DebugTextBoxOrg.DebugTextBox = txtEvent;
            DebugTextBoxOrg.AddLog = true;
            DebugTextBoxOrg.Enabled = true;
            DebugTextBoxOrg.DisplayEnabled = true;
            DebugTextBoxOrg.DebugLogger = DebugLogger;
            DebugTextBoxOrg.Level = DebugText.LogLevel.L4_info;
           
            DebugTextBox = new Common.AsyncLoggerWrapper(DebugTextBoxOrg, "DebugTextBox");

            parameter_initialize();
            ip_list_initialize();
            InitializeMDB();

            //Init lane
            for (int i = 0; i < 6; i++)
            {
                GlobalVar.lane_status[i].init(i + 1);
            }
            DebugTextBoxOrg.UpdateDebugWindow("Lanes initialized.");

            System.Timers.Timer timer = new System.Timers.Timer();
            Display_Timer = timer;

            Display_Timer.AutoReset = true;
            Display_Timer.Enabled = true;
            Display_Timer.Interval = 500;
            Display_Timer.Elapsed += new System.Timers.ElapsedEventHandler(Display_Timer_Tick);

            Event_Timer.AutoReset = true;
            Event_Timer.Enabled = true;
            Event_Timer.Interval = 200;
            Event_Timer.Elapsed += new System.Timers.ElapsedEventHandler(Event_Timer_Tick);

            tmrService.Enabled = false;
            //tmrService.Interval = 200;

            AppDomain.CurrentDomain.UnhandledException += UnhandledExceptionHandler;

            //2026-03-25 Program checks and restarts.
            if (GlobalVar.RLT_Enable)
            {
                GlobalVar.RLT_worker = new ChildProcessSupervisor(GlobalVar.TMINI_LEFT_PATH);

                //RLT
                GlobalVar.RLT_worker.ProcessStarted += delegate (int pid)
                {
                   DebugTextBox.UpdateDebugWindow("[RLT Worker Started] PID=" + pid.ToString());
                };

                GlobalVar.RLT_worker.ProcessRestarted += delegate (int pid)
                {
                    DebugTextBox.UpdateDebugWindow("[RLT Worker Restarted] PID=" + pid);
                };

                GlobalVar.RLT_worker.ProcessExited += delegate (int pid)
                {
                    DebugTextBox.UpdateDebugWindow("[RLT Worker Exited] PID=" + pid);
                };

                GlobalVar.RLT_worker.Start();

                DebugTextBox.UpdateDebugWindow("TMini Left Worker Started.");
            }

            if (GlobalVar.RRT_Enable)
            {
                GlobalVar.RRT_worker = new ChildProcessSupervisor(GlobalVar.TMINI_RIGHT_PATH);

                //RRT
                GlobalVar.RRT_worker.ProcessStarted += delegate (int pid)
                {
                    Console.WriteLine("[RRT Worker Started] PID=" + pid);
                };

                GlobalVar.RRT_worker.ProcessRestarted += delegate (int pid)
                {
                    Console.WriteLine("[RRT Worker Restarted] PID=" + pid);
                };

                GlobalVar.RRT_worker.ProcessExited += delegate (int pid)
                {
                    Console.WriteLine("[RRT Worker Exited] PID=" + pid);
                };

                GlobalVar.RRT_worker.Start();

                DebugTextBox.UpdateDebugWindow("TMini Right Worker Started.");
            }


            if (GlobalVar.CPS_Enable)
            {
                GlobalVar.CPS_worker = new ChildProcessSupervisor(GlobalVar.TMINI_CPS_PATH);

                //CPS
                GlobalVar.CPS_worker.ProcessStarted += delegate (int pid)
                {
                    Console.WriteLine("[CPS Worker Started] PID=" + pid);
                };

                GlobalVar.CPS_worker.ProcessRestarted += delegate (int pid)
                {
                    Console.WriteLine("[CPS Worker Restarted] PID=" + pid);
                };

                GlobalVar.CPS_worker.ProcessExited += delegate (int pid)
                {
                    Console.WriteLine("[CPS Worker Exited] PID=" + pid);
                };


                //Start the program.
                GlobalVar.CPS_worker.Start();

                DebugTextBox.UpdateDebugWindow("TMini CPS Worker Started.");

            }
            DebugTextBoxOrg.UpdateDebugWindow("LTSP Management " + Ver_info + " Start!");
        }
        static void UnhandledExceptionHandler(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = (Exception)e.ExceptionObject;
            DebugTextBoxOrg.UpdateDebugWindow("Unhandled exception caught: " + ex.Message + ";" +ex.StackTrace);
            // Log the error, clean up, etc.
        }
        private void parameter_initialize()
        {
            Common.IniUtil IniHandler = new Common.IniUtil(AppDomain.CurrentDomain.BaseDirectory + "INI\\Config.ini");
            
            {
                string section = "PLC";
                GlobalVar.PLC_IP = IniHandler.GetIniValue(section, "PLC_IP ", "127.0.0.1");
                GlobalVar.Dest_Port = Convert.ToInt16(IniHandler.GetIniValue(section, "Send_PORT", "8800"));
                GlobalVar.Send_Length = Convert.ToInt16(IniHandler.GetIniValue(section, "LENGTH_Send", "30"));
                GlobalVar.Receive_Length = Convert.ToInt16(IniHandler.GetIniValue(section, "LENGTH_Receive", "30"));
                GlobalVar.nInterval_Send = Convert.ToInt16(IniHandler.GetIniValue(section, "Send_Interval", "200"));

                GlobalVar.ENABLE_SAVE_LOG_BIT = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE_SAVE_LOG_BIT", "false"));
            }

            {
                string section = "FRONT_LEFT";
                GlobalVar.FLZ_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE", "false"));
                GlobalVar.FLZ_save_path = IniHandler.GetIniValue(section, "SAVE_PATH", "FLZ");
                if (!Directory.Exists(GlobalVar.FLZ_save_path)) Directory.CreateDirectory(GlobalVar.FLZ_save_path);

                GlobalVar.FLZ_sVar.location = section;
            }

            {
                string section = "FRONT_RIGHT";
                GlobalVar.FRZ_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE", "false"));
                GlobalVar.FRZ_save_path = IniHandler.GetIniValue(section, "SAVE_PATH", "FRZ");
                if (!Directory.Exists(GlobalVar.FRZ_save_path)) Directory.CreateDirectory(GlobalVar.FRZ_save_path);

                GlobalVar.FRZ_sVar.location = section;
            }

            {
                string section = "CENTER_LEFT";
                GlobalVar.CLZ_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE", "false"));
                GlobalVar.CLZ_save_path = IniHandler.GetIniValue(section, "SAVE_PATH", "CLZ");
                if (!Directory.Exists(GlobalVar.CLZ_save_path)) Directory.CreateDirectory(GlobalVar.CLZ_save_path);

                GlobalVar.CLZ_sVar.location = section;
            }

            {
                string section = "CENTER_RIGHT";
                GlobalVar.CRZ_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE", "false"));
                GlobalVar.CRZ_save_path = IniHandler.GetIniValue(section, "SAVE_PATH", "CRZ");
                if (!Directory.Exists(GlobalVar.CRZ_save_path)) Directory.CreateDirectory(GlobalVar.CRZ_save_path);

                GlobalVar.CRZ_sVar.location = section;
            }

            {
                string section = "REAR_LEFT";
                GlobalVar.RLT_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE", "false"));
                GlobalVar.RLT_port = Convert.ToInt16(IniHandler.GetIniValue(section, "PORT", "8888"));
                GlobalVar.TMINI_LEFT_PATH = IniHandler.GetIniValue(section, "PATH", "");

                GlobalVar.RLT_sVar.location = section;
            }
            {
                string section = "REAR_RIGHT";
                GlobalVar.RRT_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE", "false"));
                GlobalVar.RRT_port = Convert.ToInt16(IniHandler.GetIniValue(section, "PORT", "9999"));
                GlobalVar.TMINI_RIGHT_PATH = IniHandler.GetIniValue(section, "PATH", "");

                GlobalVar.RRT_sVar.location = section;
            }

            {
                string section = "CLODS";
                GlobalVar.CLODS_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE", "false"));
                GlobalVar.CLODS_port = Convert.ToInt16(IniHandler.GetIniValue(section, "PORT", "8003"));
            }

            {
                string section = "CPS";
                GlobalVar.CPS_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE", "false"));
                GlobalVar.CPS_port = Convert.ToInt16(IniHandler.GetIniValue(section, "PORT", "8001"));
                GlobalVar.TMINI_CPS_PATH = IniHandler.GetIniValue(section, "PATH", "");
            }

            {
                string section = "CPS_ZEDBOX";
                GlobalVar.ZB1_CPS_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE_CPS1", "false"));
                GlobalVar.ZB1_CPS_save_path = IniHandler.GetIniValue(section, "SAVE_PATH_CPS1", "ZB1_CPS");

                if (GlobalVar.ZB1_CPS_Enable)
                {
                    if (!Directory.Exists(GlobalVar.ZB1_CPS_save_path)) Directory.CreateDirectory(GlobalVar.ZB1_CPS_save_path);
                    GlobalVar.ZB1_CPS_sVar.location = "FRONT_CPS1";
                    //GlobalVar.ZB1_CPS_sVar.zedboxNum = 2;
                }

                GlobalVar.ZB2_CPS_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE_CPS2", "false"));
                GlobalVar.ZB2_CPS_save_path = IniHandler.GetIniValue(section, "SAVE_PATH_CPS2", "ZB2_CPS");

                if (GlobalVar.ZB2_CPS_Enable)
                {
                    if (!Directory.Exists(GlobalVar.ZB2_CPS_save_path)) Directory.CreateDirectory(GlobalVar.ZB2_CPS_save_path);
                    GlobalVar.ZB2_CPS_sVar.location = "FRONT_CPS2";
                    //GlobalVar.ZB2_CPS_sVar.zedboxNum = 4;
                }

                GlobalVar.ZB3_CPS_Enable = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE_CPS3", "false"));
                GlobalVar.ZB3_CPS_save_path = IniHandler.GetIniValue(section, "SAVE_PATH_CPS3", "ZB3_CPS");

                if (GlobalVar.ZB3_CPS_Enable)
                {
                    if (!Directory.Exists(GlobalVar.ZB3_CPS_save_path)) Directory.CreateDirectory(GlobalVar.ZB3_CPS_save_path);
                    GlobalVar.ZB3_CPS_sVar.location = "FRONT_CPS3";
                    //GlobalVar.ZB3_CPS_sVar.zedboxNum = 6;
                }
            }

            {
                string section = "SETUP";
                GlobalVar.zedx_near_x_mm_per_pixel = Convert.ToDouble(IniHandler.GetIniValue(section, "ZEDX_NEAR_MM_PER_PIXEL_X", "3.0"));
                GlobalVar.zedx_near_y_mm_per_pixel = Convert.ToDouble(IniHandler.GetIniValue(section, "ZEDX_NEAR_MM_PER_PIXEL_Y", "3.0"));
                GlobalVar.zedx_far_x_mm_per_pixel = Convert.ToDouble(IniHandler.GetIniValue(section, "ZEDX_FAR_MM_PER_PIXEL_X", "5.0"));
                GlobalVar.zedx_far_y_mm_per_pixel = Convert.ToDouble(IniHandler.GetIniValue(section, "ZEDX_FAR_MM_PER_PIXEL_Y", "5.0"));

                GlobalVar.tmini_near_x_mm_per_pixel = Convert.ToDouble(IniHandler.GetIniValue(section, "TMINI_NEAR_MM_PER_PIXEL_X", "3.0"));
                GlobalVar.tmini_near_y_mm_per_pixel = Convert.ToDouble(IniHandler.GetIniValue(section, "TMINI_NEAR_MM_PER_PIXEL_Y", "3.0"));
                GlobalVar.tmini_far_x_mm_per_pixel = Convert.ToDouble(IniHandler.GetIniValue(section, "TMINI_FAR_MM_PER_PIXEL_X", "5.0"));
                GlobalVar.tmini_far_y_mm_per_pixel = Convert.ToDouble(IniHandler.GetIniValue(section, "TMINI_FAR_MM_PER_PIXEL_Y", "5.0"));

                GlobalVar.Enable_Tmini_Restart = Convert.ToBoolean(IniHandler.GetIniValue(section, "ENABLE_TMINI_RESTART", "false"));
                if (GlobalVar.Enable_Tmini_Restart)
                    DebugTextBox.UpdateDebugWindow("TMini Restart on each job enabled!");
            }
        }
        private void ip_list_initialize()
        {
            Common.IniUtil IniHandler = new Common.IniUtil(AppDomain.CurrentDomain.BaseDirectory + "INI\\IP_List.ini");
            string section = "JETSON";
            for (int i = 0; i < 7; i++)
            {
                GlobalVar.jetson_ip_list[i] = IniHandler.GetIniValue(section, section + (i + 1).ToString(), "127.0.0.1");
                DebugTextBox.UpdateDebugWindow("Jetson at " + i.ToString() + " : " + GlobalVar.jetson_ip_list[i]);
            }

            //Setting ZB_CPS default IPs.
            /*
            GlobalVar.ZB1_CPS_ip = GlobalVar.jetson_ip_list[1];
            GlobalVar.ZB1_CPS_ZB_Num = 2;
           
            GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
            GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;

            GlobalVar.ZB2_CPS_ip = GlobalVar.jetson_ip_list[3];
            GlobalVar.ZB2_CPS_ZB_Num = 4;
           
            GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
            GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;

            GlobalVar.ZB3_CPS_ip = GlobalVar.jetson_ip_list[5];
            GlobalVar.ZB3_CPS_ZB_Num = 6;
            
            GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
            GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;
            */

        }
        private void InitializeMDB()
        {
            try
            {
                //-----------------------------------------------------------------------------------------------
                //    IOList
                //-----------------------------------------------------------------------------------------------
                IOListViewer = new DataListViewer(DebugTextBox, lvIOViewer,
                   AppDomain.CurrentDomain.BaseDirectory + "ConfigDB\\Stereo_Module.mdb",
                   AppDomain.CurrentDomain.BaseDirectory + "INI\\Config.ini",
                   "IOList",
                   "IOList",
                   BasicQuery,
                   AppDomain.CurrentDomain.BaseDirectory + "ConfigDB\\SCIMSIO_Message_Definition.mdb");

                performChecker.Restart();
                IOList = IOItems.SetIOItems(AppDomain.CurrentDomain.BaseDirectory + "ConfigDB\\Stereo_Module.mdb",
                DataValue1,
                PrevDataValue1,
                "SELECT * FROM IOList ORDER BY PrimaryKey;",
                   DebugTextBox);
                performChecker.Stop();
                DebugTextBox.UpdateDebugWindow("SET IO ITEMS=" + performChecker.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("IO List Initialize Error : " + ex.Message + "\r\n" + ex.StackTrace + "\r\n" + ex.Source);
            }
        }
        private void setupToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (setupForm == null)
            {
                setupForm = new formSetup();
                setupForm.FormClosed += setupForm_closed;
                setupForm.Show();
            }
        }
        private void setupForm_closed(object sender, EventArgs e)
        {
            setupForm = null;
        }
        public static bool GetBit(byte b, int bitNumber)
        {
            return (b & (1 << bitNumber)) != 0;
        }
        public static void SetBit(ref byte aByte, int pos, bool value)
        {
            if (value)
            {
                //left-shift 1, then bitwise OR
                aByte = (byte)(aByte | (1 << pos));
            }
            else
            {
                //left-shift 1, then take complement, then bitwise AND
                aByte = (byte)(aByte & ~(1 << pos));
            }
        }
        public static void SetBit(ref byte b, int bitPosition)
        {
            b = (byte)(b | (1 << bitPosition));
        }
        public static byte[] FromShortToByte(short number)
        {
            byte[] output = new byte[2];

            var byte2 = (byte)(number >> 8);
            var byte1 = (byte)(number >> 0);

            output[1] = byte1;
            output[0] = byte2;

            return output;
        }
        public static byte[] FromInt32ToByte(Int32 number)
        {
            byte[] output = new byte[4];

            var byte4 = (byte)(number >> 24);
            var byte3 = (byte)(number >> 16);
            var byte2 = (byte)(number >> 8);
            var byte1 = (byte)(number >> 0);

            output[3] = byte1;
            output[2] = byte2;
            output[1] = byte3;
            output[0] = byte4;

            return output;
        }

        private byte[] MakeCommand_CLODS(byte[] recvData)
        {
            byte[] sendData = new byte[recvData.Length];

            //Copy Heartbeat component.
            Array.Copy(recvData, sendData, 2);

            //Make Data
            if (GlobalVar.TZ_offload_cycle) SetBit(ref sendData[2], 0); // 1
            if (GlobalVar.TZ_mount_cycle) SetBit(ref sendData[2], 1); // 2
            if (GlobalVar.SPRD_TWL_Locked) SetBit(ref sendData[2], 2); // 4
            if (GlobalVar.SPRD_TWL_Unlocked) SetBit(ref sendData[2], 3); // 8
            if (GlobalVar.SPRD_Landed) SetBit(ref sendData[2], 4); // 16
            if (GlobalVar.CHS_XT) SetBit(ref sendData[2], 5); // 32
            if (GlobalVar.CHS_CST) SetBit(ref sendData[2], 6); // 32

            if (GlobalVar.LaneNum > 0 && GlobalVar.LaneNum < 7)
            {
                if (GlobalVar.CLODS_sVar.bEnableProcess) SetBit(ref sendData[3], 0);
                
                var temp_bytes = FromShortToByte(GlobalVar.LaneNum);
                Array.Copy(temp_bytes, 0, sendData, 4, 2);
            }

            return sendData;
        }
        private void ParseCommand_CLODS(byte[] recvData)
        {
            var byte2 = (byte)recvData[2];
            GlobalVar.CLODS_sVar.bModelLoaded = GetBit(byte2, 0);
            GlobalVar.CLODS_sVar.bModelInitialized = GetBit(byte2, 1);
            GlobalVar.CLODS_sVar.bCLODS_Left_Cam_Connected = GetBit(byte2, 2);
            GlobalVar.CLODS_sVar.bCLODS_Right_Cam_Connected = GetBit(byte2, 3);

            GlobalVar.CLODS_sVar.bEnabledProcess = GetBit(byte2, 5);

            var byte3 = (byte)recvData[3];
            GlobalVar.CLODS_sVar.bDetectedXT = GetBit(byte3, 0);
            GlobalVar.CLODS_sVar.bDetectedCST = GetBit(byte3, 1);
            GlobalVar.CLODS_sVar.bCLODS_Landout_Detected_Left = GetBit(byte3, 2);
            GlobalVar.CLODS_sVar.bCLODS_Landout_Detected_Right = GetBit(byte3, 3);
            GlobalVar.CLODS_sVar.bCLODS_CLPS_Detected_Left = GetBit(byte3, 4);
            GlobalVar.CLODS_sVar.bCLODS_CLPS_Detected_Right = GetBit(byte3, 5);
            GlobalVar.CLODS_sVar.bCLODS_CLPS_OK_Detected_Left = GetBit(byte3, 6);
            GlobalVar.CLODS_sVar.bCLODS_CLPS_OK_Detected_Right = GetBit(byte3, 7);
        }

        private bool HeartBeat_Check_CPS()
        {
            bool valid = (GlobalVar.prevHeartBeat_CPS != GlobalVar.currentHeartBeat_CPS);
            if (!valid && GlobalVar.prevHeartBeat_CPS == 0) valid = true; //bypass 0 == 0.
            //DebugTextBox.UpdateDebugWindow("Prev: " + GlobalVar.prevHeartBeat_CPS.ToString() + " , Current: " + GlobalVar.currentHeartBeat_CPS.ToString());
            GlobalVar.prevHeartBeat_CPS = GlobalVar.currentHeartBeat_CPS;
            return valid;
        }
        private byte[] MakeCommand_CPS(byte[] recvData)
        {
            byte[] sendData = new byte[recvData.Length];

            //Copy Heartbeat component.
            Array.Copy(recvData, sendData, 2);

            //Make Data
            if (GlobalVar.CPS_Lane_Enable[0]) SetBit(ref sendData[2], 0); // 1
            if (GlobalVar.CPS_Lane_Enable[1]) SetBit(ref sendData[2], 1); // 2
            if (GlobalVar.CPS_Lane_Enable[2]) SetBit(ref sendData[2], 2); // 4
            if (GlobalVar.CPS_Lane_Enable[3]) SetBit(ref sendData[2], 3); // 8
            if (GlobalVar.CPS_Lane_Enable[4]) SetBit(ref sendData[2], 4); // 16
            if (GlobalVar.CPS_Lane_Enable[5]) SetBit(ref sendData[2], 5); // 32

            if (GlobalVar.CPS_Lane_End_Signal[0]) SetBit(ref sendData[3], 0);
            if (GlobalVar.CPS_Lane_End_Signal[1]) SetBit(ref sendData[3], 1);
            if (GlobalVar.CPS_Lane_End_Signal[2]) SetBit(ref sendData[3], 2);
            if (GlobalVar.CPS_Lane_End_Signal[3]) SetBit(ref sendData[3], 3);
            if (GlobalVar.CPS_Lane_End_Signal[4]) SetBit(ref sendData[3], 4);
            if (GlobalVar.CPS_Lane_End_Signal[5]) SetBit(ref sendData[3], 5);

            if (GlobalVar.LaneNum > 0 && GlobalVar.LaneNum < 7)
            {
                var temp_bytes = FromShortToByte(GlobalVar.LaneNum);
                Array.Copy(temp_bytes, 0, sendData, 4, 2);
            }
            if (GlobalVar.CPS_Lane_Reset[0]) SetBit(ref sendData[6], 0);
            if (GlobalVar.CPS_Lane_Reset[1]) SetBit(ref sendData[6], 1);
            if (GlobalVar.CPS_Lane_Reset[2]) SetBit(ref sendData[6], 2);
            if (GlobalVar.CPS_Lane_Reset[3]) SetBit(ref sendData[6], 3);
            if (GlobalVar.CPS_Lane_Reset[4]) SetBit(ref sendData[6], 4);
            if (GlobalVar.CPS_Lane_Reset[5]) SetBit(ref sendData[6], 5);

            return sendData;
        }
        private void ParseCommand_CPS(byte[] recvData)
        {
            var heartbeat = (ushort)((recvData[0] << 8) + recvData[1]);

            GlobalVar.currentHeartBeat_CPS = heartbeat;
            //DebugTextBox.UpdateDebugWindow("CPS HeartBeat: " + GlobalVar.currentHeartBeat_CPS.ToString());

            //heartbeat check here.
            /*
            if (refCommVar.prevHeartBeat < heartbeat && heartbeat > 0)
            {
                refCommVar.prevHeartBeat = heartbeat;
                refCommVar.HeartBeat_missCount = 0;
                refCommVar.bHeartbeat_Fault = false;
            }
            else
            {
                refCommVar.prevHeartBeat = heartbeat;
                refCommVar.HeartBeat_missCount++;
                if (refCommVar.HeartBeat_missCount > 10)
                {
                    //DebugTextBox.UpdateDebugWindow("HeartBeat-Error on " + refCommVar.location);
                    refCommVar.bHeartbeat_Fault = true;
                }
            }
            */
            var byte2 = (byte)recvData[2];
            GlobalVar.CPS_Lane_Enabled[0] = GetBit(byte2, 0);
            GlobalVar.CPS_Lane_Enabled[1] = GetBit(byte2, 1);
            GlobalVar.CPS_Lane_Enabled[2] = GetBit(byte2, 2);
            GlobalVar.CPS_Lane_Enabled[3] = GetBit(byte2, 3);
            GlobalVar.CPS_Lane_Enabled[4] = GetBit(byte2, 4);
            GlobalVar.CPS_Lane_Enabled[5] = GetBit(byte2, 5);

            if (GlobalVar.CPS_Lane_Enable[0]) GlobalVar.CPS_Lane_RD[0] = (short)((recvData[3] << 8) + recvData[4]);
            if (GlobalVar.CPS_Lane_Enable[1]) GlobalVar.CPS_Lane_RD[1] = (short)((recvData[5] << 8) + recvData[6]);
            if (GlobalVar.CPS_Lane_Enable[2]) GlobalVar.CPS_Lane_RD[2] = (short)((recvData[7] << 8) + recvData[8]);
            if (GlobalVar.CPS_Lane_Enable[3]) GlobalVar.CPS_Lane_RD[3] = (short)((recvData[9] << 8) + recvData[10]);
            if (GlobalVar.CPS_Lane_Enable[4]) GlobalVar.CPS_Lane_RD[4] = (short)((recvData[11] << 8) + recvData[12]);
            if (GlobalVar.CPS_Lane_Enable[5]) GlobalVar.CPS_Lane_RD[5] = (short)((recvData[13] << 8) + recvData[14]);

            var byte15 = (byte)recvData[15];

            var temp = GetBit(byte15, 0);
            if (temp != GlobalVar.CPS_Lane_Completed[0] && !GlobalVar.CPS_Lane_Completed[0])
            {
                //CPS on Lane1 completed, Enable should go off.
                int index = 0; string lnum = "1";

                if (GlobalVar.lane_status[index].bCPS_Running)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Running Stop");
                    GlobalVar.lane_status[index].bCPS_Running = false;
                }
                if (GlobalVar.CPS_Lane_Enable[index])
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Disabled");
                    GlobalVar.CPS_Lane_Enable[index] = false;
                }
                if (!GlobalVar.lane_status[index].bCPS_Performed)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Performed");
                    GlobalVar.lane_status[index].bCPS_Performed = true;
                }

                //GlobalVar.CPS_Lane_Enable[0] = false;
                DebugTextBox.UpdateDebugWindow("Lane 1 - CPS Completed."); 
            }
            //falling edge
            else if (temp != GlobalVar.CPS_Lane_Completed[0] && GlobalVar.CPS_Lane_Completed[0])
            {
                GlobalVar.CPS_Lane_Reset[0] = false;
                GlobalVar.lane_status[0].bCPS_Performed = false;
            }
            GlobalVar.CPS_Lane_Completed[0] = temp;

            temp = GetBit(byte15, 1);
            if (temp != GlobalVar.CPS_Lane_Completed[1] && !GlobalVar.CPS_Lane_Completed[1])
            {
                //CPS on Lane2 completed, Enable should go off.
                //GlobalVar.CPS_Lane_Enable[1] = false;
                int index = 1; string lnum = "2";
                if (GlobalVar.lane_status[index].bCPS_Running)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Running Stop");
                    GlobalVar.lane_status[index].bCPS_Running = false;
                }
                if (GlobalVar.CPS_Lane_Enable[index])
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Disabled");
                    GlobalVar.CPS_Lane_Enable[index] = false;
                }
                if (!GlobalVar.lane_status[index].bCPS_Performed)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Performed");
                    GlobalVar.lane_status[index].bCPS_Performed = true;
                }

                DebugTextBox.UpdateDebugWindow("Lane 2 - CPS Completed.");
            }
            else if (temp != GlobalVar.CPS_Lane_Completed[1] && GlobalVar.CPS_Lane_Completed[1])
            {
                GlobalVar.CPS_Lane_Reset[1] = false;
                GlobalVar.lane_status[1].bCPS_Performed = false;
            }
            GlobalVar.CPS_Lane_Completed[1] = temp;

            temp = GetBit(byte15, 2);
            if (temp != GlobalVar.CPS_Lane_Completed[2] && !GlobalVar.CPS_Lane_Completed[2])
            {
                //CPS on Lane3 completed, Enable should go off.
                //GlobalVar.CPS_Lane_Enable[2] = false;
                int index = 2; string lnum = "3";
                if (GlobalVar.lane_status[index].bCPS_Running)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Running Stop");
                    GlobalVar.lane_status[index].bCPS_Running = false;
                }
                if (GlobalVar.CPS_Lane_Enable[index])
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Disabled");
                    GlobalVar.CPS_Lane_Enable[index] = false;
                }
                if (!GlobalVar.lane_status[index].bCPS_Performed)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Performed");
                    GlobalVar.lane_status[index].bCPS_Performed = true;
                }

                DebugTextBox.UpdateDebugWindow("Lane 3 - CPS Completed.");
            }
            else if (temp != GlobalVar.CPS_Lane_Completed[2] && GlobalVar.CPS_Lane_Completed[2])
            {
                GlobalVar.CPS_Lane_Reset[2] = false;
                GlobalVar.lane_status[2].bCPS_Performed = false;
            }
            GlobalVar.CPS_Lane_Completed[2] = temp;

            temp = GetBit(byte15, 3);
            if (temp != GlobalVar.CPS_Lane_Completed[3] && !GlobalVar.CPS_Lane_Completed[3])
            {
                //CPS on Lane4 completed, Enable should go off.
                //GlobalVar.CPS_Lane_Enable[3] = false;
                int index = 3; string lnum = "4";
                if (GlobalVar.lane_status[index].bCPS_Running)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Running Stop");
                    GlobalVar.lane_status[index].bCPS_Running = false;
                }
                if (GlobalVar.CPS_Lane_Enable[index])
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Disabled");
                    GlobalVar.CPS_Lane_Enable[index] = false;
                }
                if (!GlobalVar.lane_status[index].bCPS_Performed)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Performed");
                    GlobalVar.lane_status[index].bCPS_Performed = true;
                }

                DebugTextBox.UpdateDebugWindow("Lane 4 - CPS Completed.");
            }
            else if (temp != GlobalVar.CPS_Lane_Completed[3] && GlobalVar.CPS_Lane_Completed[3])
            {
                GlobalVar.CPS_Lane_Reset[3] = false;
                GlobalVar.lane_status[3].bCPS_Performed = false;
            }
            GlobalVar.CPS_Lane_Completed[3] = temp;

            temp = GetBit(byte15, 4);
            if (temp != GlobalVar.CPS_Lane_Completed[4] && !GlobalVar.CPS_Lane_Completed[4])
            {
                //CPS on Lane5 completed, Enable should go off.
                //GlobalVar.CPS_Lane_Enable[4] = false;
                int index = 4; string lnum = "5";
                if (GlobalVar.lane_status[index].bCPS_Running)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Running Stop");
                    GlobalVar.lane_status[index].bCPS_Running = false;
                }
                if (GlobalVar.CPS_Lane_Enable[index])
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Disabled");
                    GlobalVar.CPS_Lane_Enable[index] = false;
                }
                if (!GlobalVar.lane_status[index].bCPS_Performed)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Performed");
                    GlobalVar.lane_status[index].bCPS_Performed = true;
                }

                DebugTextBox.UpdateDebugWindow("Lane 5 - CPS Completed.");
            }
            else if (temp != GlobalVar.CPS_Lane_Completed[4] && GlobalVar.CPS_Lane_Completed[4])
            {
                GlobalVar.CPS_Lane_Reset[4] = false;
            }
            GlobalVar.CPS_Lane_Completed[4] = temp;

            temp = GetBit(byte15, 5);
            if (temp != GlobalVar.CPS_Lane_Completed[5] && !GlobalVar.CPS_Lane_Completed[5])
            {
                //CPS on Lane6 completed, Enable should go off.
                //GlobalVar.CPS_Lane_Enable[5] = false;
                int index = 5; string lnum = "6";
                if (GlobalVar.lane_status[index].bCPS_Running)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Running Stop");
                    GlobalVar.lane_status[index].bCPS_Running = false;
                }
                if (GlobalVar.CPS_Lane_Enable[index])
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Disabled");
                    GlobalVar.CPS_Lane_Enable[index] = false;
                }
                if (!GlobalVar.lane_status[index].bCPS_Performed)
                {
                    DebugTextBox.UpdateDebugWindow("Lane " + lnum + " CPS Performed");
                    GlobalVar.lane_status[index].bCPS_Performed = true;
                }

                DebugTextBox.UpdateDebugWindow("Lane 6 - CPS Completed.");
            }
            else if (temp != GlobalVar.CPS_Lane_Completed[5] && GlobalVar.CPS_Lane_Completed[5])
            {
                GlobalVar.CPS_Lane_Reset[5] = false;
                GlobalVar.lane_status[5].bCPS_Performed = false;
            }
            GlobalVar.CPS_Lane_Completed[5] = temp;


            GlobalVar.CPS_Lane_Fault[0] = (short)((recvData[21] << 8) + recvData[22]);
            GlobalVar.CPS_Lane_Fault[1] = (short)((recvData[23] << 8) + recvData[24]);
            GlobalVar.CPS_Lane_Fault[2] = (short)((recvData[25] << 8) + recvData[26]);
            GlobalVar.CPS_Lane_Fault[3] = (short)((recvData[27] << 8) + recvData[28]);
            GlobalVar.CPS_Lane_Fault[4] = (short)((recvData[29] << 8) + recvData[30]);
            GlobalVar.CPS_Lane_Fault[5] = (short)((recvData[31] << 8) + recvData[32]);
        }

        private byte[] MakeCommand(byte[] recvData, ref SocketVar refCommVar)
        {
            byte[] sendData = new byte[recvData.Length];

            //Copy Heartbeat component.
            Array.Copy(recvData, sendData, 2);

            //Make data 
            if (GlobalVar.TZ_offload_cycle) SetBit(ref sendData[2], 0); // 1
            if (GlobalVar.TZ_mount_cycle) SetBit(ref sendData[2], 1); //2 
            if (GlobalVar.Job_Pos_B) SetBit(ref sendData[2], 2);//4
            if (GlobalVar.Job_Pos_S) SetBit(ref sendData[2], 3);//8
            if (GlobalVar.Job_Pos_C) SetBit(ref sendData[2], 4);//16
            if (GlobalVar.SPRD_TWL_Locked) SetBit(ref sendData[2], 5);//32
            if (GlobalVar.SPRD_TWL_Unlocked) SetBit(ref sendData[2], 6);//64
            if (GlobalVar.SPRD_Landed) SetBit(ref sendData[2], 7);//128

            if (GlobalVar.SPRD_20ft) SetBit(ref sendData[3], 0); // 1
            if (GlobalVar.SPRD_40ft) SetBit(ref sendData[3], 1); // 1
            if (GlobalVar.SPRD_45ft) SetBit(ref sendData[3], 2); // 1
            if (GlobalVar.Hoist_Stopped) SetBit(ref sendData[3], 3); // 1
            if (GlobalVar.Trolley_Stopped) SetBit(ref sendData[3], 4); // 1
            if (GlobalVar.Gantry_Stopped) SetBit(ref sendData[3], 5); // 1
            if (GlobalVar.Above_Safe_Height) SetBit(ref sendData[3], 6); // 1

            //Leave bytes 4,5 off for additional job information.
            if (GlobalVar.CHS_20ft) SetBit(ref sendData[4], 0); // 1
            if (GlobalVar.CHS_40ft) SetBit(ref sendData[4], 1); // 1
            if (GlobalVar.CHS_45ft) SetBit(ref sendData[4], 2); // 1
            if (GlobalVar.CHS_XT) SetBit(ref sendData[4], 3); // 1
            if (GlobalVar.CHS_CST) SetBit(ref sendData[4], 4); // 1


            var temp_bytes = FromShortToByte(GlobalVar.Target_Height_Pos_mm);
            Array.Copy(temp_bytes, 0, sendData, 6, 2);

            var temp_bytes2 = FromShortToByte(GlobalVar.Current_Hoist_Pos_mm);
            Array.Copy(temp_bytes2, 0, sendData, 8, 2);

            //Word
            var temp_bytes3 = FromInt32ToByte(GlobalVar.Current_Trolley_Pos_mm);
            Array.Copy(temp_bytes3, 0, sendData, 10, 4);

            //Word
            var temp_bytes4 = FromInt32ToByte(GlobalVar.Target_Trolley_Pos_mm);
            Array.Copy(temp_bytes4, 0, sendData, 14, 4);

            //Byte18: Sensor command bits
            if (refCommVar.bEnableStream) SetBit(ref sendData[18], 0); // 1)
            if (refCommVar.bEnableProcess) SetBit(ref sendData[18], 1); // 1)
            if (refCommVar.bEnableLogging)
            {
                if (refCommVar.bRetrieve_Completed) refCommVar.bRetrieve_Completed = false;
                if (!refCommVar.bLoggingTriggered) refCommVar.bLoggingTriggered = true;
                SetBit(ref sendData[18], 2); // 1)
            }
            if (refCommVar.bRetrieve_Completed) SetBit(ref sendData[18], 3);
            if (GlobalVar.Enable_Save_Logs) SetBit(ref sendData[18], 4); // 1)
            //ZedX.
            if (refCommVar.bEnableOccupancyCheck_Left) SetBit(ref sendData[18], 5);
            if (refCommVar.bEnableOccupancyCheck_Right) SetBit(ref sendData[18], 6);

            //short lane num from 20, 21
            var temp_bytes2021 = FromShortToByte(GlobalVar.LaneNum);
            Array.Copy(temp_bytes2021, 0, sendData, 20, 2);
            
            return sendData;

        }
        private void ParseCommand(byte[] recvData, ref SocketVar refCommVar)
        { 
            //parse heartbeat
            //Byte 0, 1 - heartbeat (no need to parse)
            var heartbeat = (ushort)((recvData[0] << 8) + recvData[1]);
            //heartbeat check here.
            if (refCommVar.prevHeartBeat < heartbeat && heartbeat > 0)
            {
                refCommVar.prevHeartBeat = heartbeat;
                refCommVar.HeartBeat_missCount = 0;
                refCommVar.bHeartbeat_Fault = false;
            }
            else
            {
                refCommVar.prevHeartBeat = heartbeat;
                refCommVar.HeartBeat_missCount++;
                if (refCommVar.HeartBeat_missCount > 10)
                {
                    //DebugTextBox.UpdateDebugWindow("HeartBeat-Error on " + refCommVar.location);
                    refCommVar.bHeartbeat_Fault = true;
                }
            }

            var byte2 = (byte)recvData[2];
            refCommVar.bModelLoaded = GetBit(byte2, 0);
            refCommVar.bModelInitialized = GetBit(byte2, 1);
            refCommVar.bSensorConnected = GetBit(byte2, 2);
            refCommVar.bSensorFault = GetBit(byte2, 3);
            refCommVar.bEnabledStream = GetBit(byte2, 4);
            refCommVar.bEnabledProcess = GetBit(byte2, 5);
            refCommVar.bEnabledLogging = GetBit(byte2, 6);
            
            //Bytes 3~6: detected cone_x
            {
                int StartIndex = 3;
                int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                               (recvData[StartIndex + 1] << 16) |
                               (recvData[StartIndex + 2] << 8) |
                               (recvData[StartIndex + 3]);
                refCommVar.detectedCone_x = intValue;// BitConverter.ToInt32(recvData, StartIndex);
            }
            //Bytes 7~10: detected cone_y
            {
                int StartIndex = 7;
                int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                               (recvData[StartIndex + 1] << 16) |
                               (recvData[StartIndex + 2] << 8) |
                               (recvData[StartIndex + 3]);
                refCommVar.detectedCone_y = intValue;// BitConverter.ToInt32(recvData, StartIndex);
            }
            //Bytes 11~14: detected cone_prob
            {
                int StartIndex = 11;
                int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                               (recvData[StartIndex + 1] << 16) |
                               (recvData[StartIndex + 2] << 8) |
                               (recvData[StartIndex + 3]);
                refCommVar.detectedCone_prob = intValue;// BitConverter.ToInt32(recvData, StartIndex);
            }

            //Bytes 15~18: detected cntr_x
            {
                int StartIndex = 15;
                int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                               (recvData[StartIndex + 1] << 16) |
                               (recvData[StartIndex + 2] << 8) |
                               (recvData[StartIndex + 3]);
                refCommVar.detectedCntr_x = intValue;// BitConverter.ToInt32(recvData, StartIndex);
            }
            //Bytes 19~22: detected cntr_y
            {
                int StartIndex = 19;
                int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                               (recvData[StartIndex + 1] << 16) |
                               (recvData[StartIndex + 2] << 8) |
                               (recvData[StartIndex + 3]);
                refCommVar.detectedCntr_y = intValue;// BitConverter.ToInt32(recvData, StartIndex);
            }
            //Bytes 23~16: detected cntr_prob
            {
                int StartIndex = 23;
                int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                               (recvData[StartIndex + 1] << 16) |
                               (recvData[StartIndex + 2] << 8) |
                               (recvData[StartIndex + 3]);
                refCommVar.detectedCntr_prob = intValue;// BitConverter.ToInt32(recvData, StartIndex);
            }

            var byte27 = (byte)recvData[27];
            refCommVar.bDetectedXT = GetBit(byte27, 0);
            refCommVar.bDetectedCST = GetBit(byte27, 1);
            refCommVar.bDetectedUnknown = GetBit(byte27, 2);
            refCommVar.bLandout_Detected = GetBit(byte27, 3);
            refCommVar.bCLPS_Detected = GetBit(byte27, 4);
            refCommVar.bCLPS_OK_Detected = GetBit(byte27, 5);
            refCommVar.bLandOK_Detected = GetBit(byte27, 6);

            //Bytes 28~31: devout_x
            {
                int StartIndex = 28;
                int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                               (recvData[StartIndex+1] << 16) |
                               (recvData[StartIndex+2] << 8) |
                               (recvData[StartIndex+3]);

                refCommVar.devOut_x = intValue;// BitConverter.ToInt32(recvData, StartIndex);

                if (refCommVar.devOut_x != -10000)
                {
                    if (refCommVar.location.Contains("FRONT"))
                    {
                        if (true)//(GlobalVar.CHS_45ft)
                        {
                            refCommVar.devOut_x_mm = Convert.ToInt32(refCommVar.devOut_x * GlobalVar.zedx_near_x_mm_per_pixel);
                        }
                        else
                        {
                            refCommVar.devOut_x_mm = Convert.ToInt32(refCommVar.devOut_x * GlobalVar.zedx_far_x_mm_per_pixel);
                        }
                    }
                    else if (refCommVar.location.Contains("CENTER"))
                    {
                        if (true)//GlobalVar.Job_Pos_S || (GlobalVar.CHS_40ft && GlobalVar.Job_Pos_B))
                        {
                            refCommVar.devOut_x_mm = Convert.ToInt32(refCommVar.devOut_x * GlobalVar.zedx_near_x_mm_per_pixel);
                        }
                        else
                        {
                            refCommVar.devOut_x_mm = Convert.ToInt32(refCommVar.devOut_x * GlobalVar.zedx_far_x_mm_per_pixel);
                        }
                    }
                    else //rear
                    {
                        if (GlobalVar.SPRD_20ft && GlobalVar.Job_Pos_C)
                        {
                            refCommVar.devOut_x_mm = Convert.ToInt32(refCommVar.devOut_x * GlobalVar.tmini_far_x_mm_per_pixel);
                        }
                        else
                        {
                            refCommVar.devOut_x_mm = Convert.ToInt32(refCommVar.devOut_x * GlobalVar.tmini_near_x_mm_per_pixel);
                        }
                    }
                }
                else
                {
                    refCommVar.devOut_x_mm = refCommVar.devOut_x;
                }
            }
            //Bytes 32~35: devout_y
            {
                int StartIndex = 32;
                int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                               (recvData[StartIndex + 1] << 16) |
                               (recvData[StartIndex + 2] << 8) |
                               (recvData[StartIndex + 3]);
                refCommVar.devOut_y = intValue;// BitConverter.ToInt32(recvData, StartIndex);

                if (refCommVar.devOut_y != -10000)
                {
                    if (refCommVar.location.Contains("FRONT"))
                    {
                        if (true)//(GlobalVar.CHS_45ft)
                        {
                            refCommVar.devOut_y_mm = Convert.ToInt32(refCommVar.devOut_y * GlobalVar.zedx_near_y_mm_per_pixel);
                        }
                        else
                        {
                            refCommVar.devOut_y_mm = Convert.ToInt32(refCommVar.devOut_y * GlobalVar.zedx_far_y_mm_per_pixel);
                        }
                    }
                    else if (refCommVar.location.Contains("CENTER"))
                    {
                        if (true)// (GlobalVar.Job_Pos_S || (GlobalVar.CHS_40ft && GlobalVar.Job_Pos_B))
                        {
                            refCommVar.devOut_y_mm = Convert.ToInt32(refCommVar.devOut_y * GlobalVar.zedx_near_y_mm_per_pixel);
                        }
                        else
                        {
                            refCommVar.devOut_y_mm = Convert.ToInt32(refCommVar.devOut_y * GlobalVar.zedx_far_y_mm_per_pixel);
                        }
                    }
                    else //rear
                    {
                        if (GlobalVar.SPRD_20ft && GlobalVar.Job_Pos_C)
                        {
                            refCommVar.devOut_y_mm = Convert.ToInt32(refCommVar.devOut_y * GlobalVar.tmini_far_y_mm_per_pixel);
                        }
                        else
                        {
                            refCommVar.devOut_y_mm = Convert.ToInt32(refCommVar.devOut_y * GlobalVar.tmini_near_y_mm_per_pixel);
                        }
                    }
                }
                else
                {
                    refCommVar.devOut_y_mm = refCommVar.devOut_y;
                }
            }

            //does not apply to TMINI applications
            if (!refCommVar.location.Contains("REAR"))
            {
                var devOut_pca_x = (ushort)((recvData[36] << 8) + recvData[37]);
                var devOut_pca_y = (ushort)((recvData[38] << 8) + recvData[39]);
                var devOut_pca_z = (ushort)((recvData[40] << 8) + recvData[41]);

                refCommVar.devOut_pca_x = Convert.ToInt32(devOut_pca_x);
                refCommVar.devOut_pca_y = Convert.ToInt32(devOut_pca_y);
                refCommVar.devOut_pca_z = Convert.ToInt32(devOut_pca_z);

                var byte42 = (byte)recvData[42];
                refCommVar.bLandout_Detected_pca = GetBit(byte42, 0);
                refCommVar.bCLPS_Detected_pca = GetBit(byte42, 1);
                refCommVar.bCLPS_OK_Detected_pca = GetBit(byte42, 2);

                //New here.
                refCommVar.bDetected_hole = GetBit(byte42, 3);
                refCommVar.bDetected_cone = GetBit(byte42, 4);

                refCommVar.bCLPS_OK_Detected_pca_only = GetBit(byte42, 5);
                refCommVar.bCLPS_Detected_Out = GetBit(byte42, 6);
                refCommVar.bCLPS_OK_Detected_Out = GetBit(byte42, 7);

                var byte43 = (byte)recvData[43];
                if (refCommVar.bEnableOccupancyCheck_Left)
                {
                    bool temp_bOccupied_Left = GetBit(byte43, 0);
                    if (temp_bOccupied_Left != refCommVar.bOccupied_Left && !refCommVar.bOccupied_Left)
                    {
                        if (!refCommVar.bValid_Occupancy_Result_Left) refCommVar.bValid_Occupancy_Result_Left = true;
                        DebugTextBox.UpdateDebugWindow("Occupied Left on " + refCommVar.location + ", ZB:" + refCommVar.zedboxNum.ToString());
                    }
                    refCommVar.bOccupied_Left = temp_bOccupied_Left;

                    bool temp_bEmpty_Left = GetBit(byte43, 2);
                    if (temp_bEmpty_Left != refCommVar.bEmpty_Left && !refCommVar.bEmpty_Left)
                    {
                        if (!refCommVar.bValid_Occupancy_Result_Left) refCommVar.bValid_Occupancy_Result_Left = true;
                        DebugTextBox.UpdateDebugWindow("Empty Left on " + refCommVar.location + ", ZB:" + refCommVar.zedboxNum.ToString());
                    }
                    refCommVar.bEmpty_Left = temp_bEmpty_Left;
                }

                if (refCommVar.bEnableOccupancyCheck_Right)
                {
                    bool temp_bOccupied_Right = GetBit(byte43, 1);
                    if (temp_bOccupied_Right != refCommVar.bOccupied_Right && !refCommVar.bOccupied_Right)
                    {
                        if (!refCommVar.bValid_Occupancy_Result_Right) refCommVar.bValid_Occupancy_Result_Right = true;
                        DebugTextBox.UpdateDebugWindow("Occupied Right on " + refCommVar.location + ", ZB:" + refCommVar.zedboxNum.ToString());
                    }
                    refCommVar.bOccupied_Right = temp_bOccupied_Right;

                    bool temp_bEmpty_Right = GetBit(byte43, 3);
                    if (temp_bEmpty_Right != refCommVar.bEmpty_Right && !refCommVar.bEmpty_Right)
                    {
                        if (!refCommVar.bValid_Occupancy_Result_Right) refCommVar.bValid_Occupancy_Result_Right = true;
                        DebugTextBox.UpdateDebugWindow("Empty Right on " + refCommVar.location + ", ZB:" + refCommVar.zedboxNum.ToString());
                    }
                    refCommVar.bEmpty_Right = temp_bEmpty_Right;
                }

                //Get last logged file
                int logfilelen = (byte)recvData[50];
                //DebugTextBox.UpdateDebugWindow("logfilelen: " + logfilelen.ToString());

                if (logfilelen > 0)
                {
                    string last_log_file = Encoding.UTF8.GetString(recvData, 51, logfilelen);
                    //DebugTextBox.UpdateDebugWindow("Last log file: " + last_log_file);

                    if (refCommVar.location == "FRONT_LEFT")
                    {
                        if (GlobalVar.FLZ_last_save_filename != last_log_file)
                        {
                            DebugTextBox.UpdateDebugWindow("FLZ - New log file path: " + last_log_file + "\n");
                            GlobalVar.FLZ_last_save_filename = last_log_file;
                        }
                    }
                    else if (refCommVar.location == "FRONT_RIGHT")
                    {
                        if (GlobalVar.FRZ_last_save_filename != last_log_file)
                        {
                            DebugTextBox.UpdateDebugWindow("FRZ - New log file path: " + last_log_file + "\n");
                            GlobalVar.FRZ_last_save_filename = last_log_file;
                        }
                    }
                    else if (refCommVar.location == "CENTER_LEFT")
                    {
                        if (GlobalVar.CLZ_last_save_filename != last_log_file)
                        {
                            DebugTextBox.UpdateDebugWindow("CLZ - New log file path: " + last_log_file + "\n");
                            GlobalVar.CLZ_last_save_filename = last_log_file;
                        }
                    }
                    else if (refCommVar.location == "CENTER_RIGHT")
                    {
                        if (GlobalVar.CRZ_last_save_filename != last_log_file)
                        {
                            DebugTextBox.UpdateDebugWindow("CRZ - New log file path: " + last_log_file + "\n");
                            GlobalVar.CRZ_last_save_filename = last_log_file;
                        }
                    }
                    else if (refCommVar.location == "FRONT_CPS1")
                    {
                        if (GlobalVar.ZB1_CPS_last_save_filename != last_log_file)
                        {
                            DebugTextBox.UpdateDebugWindow("ZB1_CPS - New log file path: " + last_log_file + "\n");
                            GlobalVar.ZB1_CPS_last_save_filename = last_log_file;
                        }
                    }
                    else if (refCommVar.location == "FRONT_CPS2")
                    {
                        if (GlobalVar.ZB2_CPS_last_save_filename != last_log_file)
                        {
                            DebugTextBox.UpdateDebugWindow("ZB2_CPS - New log file path: " + last_log_file + "\n");
                            GlobalVar.ZB2_CPS_last_save_filename = last_log_file;
                        }
                    }
                    else if (refCommVar.location == "FRONT_CPS3")
                    {
                        if (GlobalVar.ZB3_CPS_last_save_filename != last_log_file)
                        {
                            DebugTextBox.UpdateDebugWindow("ZB3_CPS - New log file path: " + last_log_file + "\n");
                            GlobalVar.ZB3_CPS_last_save_filename = last_log_file;
                        }
                    }
                }
            }
            else
            {
                //For T-MINI
                //Bytes 36~39
                {
                    int StartIndex = 36;
                    int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                                   (recvData[StartIndex + 1] << 16) |
                                   (recvData[StartIndex + 2] << 8) |
                                   (recvData[StartIndex + 3]);

                    refCommVar.devOut_pca_x = intValue;// BitConverter.ToInt32(recvData, StartIndex);
                }
                //Bytes 40~43
                {
                    int StartIndex = 40;
                    int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                                   (recvData[StartIndex + 1] << 16) |
                                   (recvData[StartIndex + 2] << 8) |
                                   (recvData[StartIndex + 3]);

                    refCommVar.devOut_pca_y = intValue;// BitConverter.ToInt32(recvData, StartIndex);
                }
                //Bytes 44~47
                {
                    int StartIndex = 44;
                    int intValue = (recvData[StartIndex] << 24) | // Reverse order: highest byte first
                                   (recvData[StartIndex + 1] << 16) |
                                   (recvData[StartIndex + 2] << 8) |
                                   (recvData[StartIndex + 3]);

                    refCommVar.devOut_pca_z = intValue;// BitConverter.ToInt32(recvData, StartIndex);
                }

                var byte48 = (byte)recvData[48];
                refCommVar.bLandout_Detected_pca = GetBit(byte48, 0);
                refCommVar.bCLPS_Detected_pca = GetBit(byte48, 1);
                refCommVar.bCLPS_OK_Detected_pca = GetBit(byte48, 2);

                //new here.
                refCommVar.bDetected_hole = GetBit(byte48, 3);
                refCommVar.bDetected_cone = GetBit(byte48, 4);

                refCommVar.bCLPS_OK_Detected_pca_only = GetBit(byte48, 5);
                refCommVar.bCLPS_Detected_Out = GetBit(byte48, 6);
                refCommVar.bCLPS_OK_Detected_Out = GetBit(byte48, 7);
            }

            //2025.03.14
            bool tempD = GetBit(byte2, 7);
            //On rising Edge.
            if (tempD != refCommVar.bRetrieve_Data_Ready && tempD == true)
            {
                if (((!refCommVar.bEnabledLogging && !refCommVar.bEnabledProcess) || (refCommVar.bEnableOccupancyCheck_Left || refCommVar.bEnableOccupancyCheck_Right)) && !refCommVar.bRetrieve_Completed)
                {
                    DebugTextBox.UpdateDebugWindow("Retrieve Data Requested on " + refCommVar.location);
                    if (refCommVar.location == "FRONT_LEFT")
                    {
                        if (GlobalVar.FLZ_last_retrieved_filename != GlobalVar.FLZ_last_save_filename && !GlobalVar.FLZ_Retrieve_thread_on)
                        {
                            GlobalVar.FLZ_Retrieve_thread_on = true;
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("FRONT_LEFT");

                            
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }
                    else if (refCommVar.location == "FRONT_RIGHT")
                    {
                        if (GlobalVar.FRZ_last_retrieved_filename != GlobalVar.FRZ_last_save_filename && !GlobalVar.FRZ_Retrieve_thread_on)
                        {
                            GlobalVar.FRZ_Retrieve_thread_on = true;
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("FRONT_RIGHT");

                          
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }
                    else if (refCommVar.location == "CENTER_LEFT")
                    {
                        if (GlobalVar.CLZ_last_retrieved_filename != GlobalVar.CLZ_last_save_filename && !GlobalVar.CLZ_Retrieve_thread_on)
                        {
                            GlobalVar.CLZ_Retrieve_thread_on = true;
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("CENTER_LEFT");
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }
                    else if (refCommVar.location == "CENTER_RIGHT")
                    {
                        if (GlobalVar.CRZ_last_retrieved_filename != GlobalVar.CRZ_last_save_filename && !GlobalVar.CRZ_Retrieve_thread_on)
                        {
                            GlobalVar.CRZ_Retrieve_thread_on = true;
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("CENTER_RIGHT");

                           
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }

                    else if (refCommVar.location == "FRONT_CPS1")
                    {
                        if (GlobalVar.ZB1_CPS_last_retrieved_filename != GlobalVar.ZB1_CPS_last_save_filename && !GlobalVar.ZB1_CPS_Retrieve_thread_on)
                        {

                            GlobalVar.ZB1_CPS_Retrieve_thread_on = true;
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("FRONT_CPS1");

                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }
                    else if (refCommVar.location == "FRONT_CPS2")
                    {
                        if (GlobalVar.ZB2_CPS_last_retrieved_filename != GlobalVar.ZB2_CPS_last_save_filename && !GlobalVar.ZB2_CPS_Retrieve_thread_on)
                        {
                            GlobalVar.ZB2_CPS_Retrieve_thread_on = true;
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("FRONT_CPS2");

                           
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }
                    else if (refCommVar.location == "FRONT_CPS3")
                    {
                        if (GlobalVar.ZB3_CPS_last_retrieved_filename != GlobalVar.ZB3_CPS_last_save_filename && !GlobalVar.ZB3_CPS_Retrieve_thread_on)
                        {
                            GlobalVar.ZB3_CPS_Retrieve_thread_on = true;
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("FRONT_CPS3");

                           
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }

                    /*
                    else if (refCommVar.location == "FRONT_RIGHT")
                    {
                        if (GlobalVar.FRZ_last_retrieved_filename != GlobalVar.FRZ_last_save_filename)
                        {
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("FRONT_RIGHT");
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }
                    else if (refCommVar.location == "CENTER_LEFT")
                    {
                        if (GlobalVar.CLZ_last_retrieved_filename != GlobalVar.CLZ_last_save_filename)
                        {
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("CENTER_LEFT");
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }
                    else if (refCommVar.location == "CENTER_RIGHT")
                    {
                        if (GlobalVar.CRZ_last_retrieved_filename != GlobalVar.CRZ_last_save_filename)
                        {
                            //retrieve in separate thread?
                            Thread retrieveDataThread = new Thread(GetFileSCP);
                            retrieveDataThread.Start("CENTER_RIGHT");
                        }
                        else
                        {
                            DebugTextBox.UpdateDebugWindow("Filename update has not been made!");
                        }
                    }
                    */
                }
            }
            else if (tempD != refCommVar.bRetrieve_Data_Ready && tempD == false)
            {

                if (refCommVar.location.Contains("CPS"))
                {
                    //falling edge.
                    if (refCommVar.bEnableOccupancyCheck_Left || refCommVar.bEnableOccupancyCheck_Right)
                    {
                        //reset retrieve completed flag.
                        //if (refCommVar.bOccupied_Left) refCommVar.bEnableOccupancyCheck_Left = false;
                        //if (refCommVar.bOccupied_Right) refCommVar.bEnableOccupancyCheck_Right = false;

                        refCommVar.bRetrieve_Completed = false;
                        DebugTextBox.UpdateDebugWindow("Retrieve Data Reset on " + refCommVar.location);
                    }
                }
            }
            refCommVar.bRetrieve_Data_Ready = tempD;
        }

        private static void GetFileSCP(object location)
        {
            try
            {
                string loc = (string)location;
                if (loc == "FRONT_LEFT")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.FLZ_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.FLZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.FLZ_last_save_filename);
                        GlobalVar.FLZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.FLZ_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.FLZ_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.FLZ_last_save_filename);

                    string[] getFiles = new string[2];
                    getFiles[0] = targetFilename + ".svo2";
                    getFiles[1] = targetFilename + ".tar.gz";

                    if (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.FLZ_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.FLZ_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.FLZ_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.FLZ_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.FLZ_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    }
                    GlobalVar.FLZ_last_retrieved_filename = GlobalVar.FLZ_last_save_filename;
                    GlobalVar.FLZ_sVar.bRetrieve_Completed = true;

                    GlobalVar.FLZ_Retrieve_thread_on = false;

                }
                else if (loc == "FRONT_RIGHT")
                {

                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.FRZ_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.FRZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.FRZ_last_save_filename);
                        GlobalVar.FRZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.FRZ_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");
                    
                    var targetDirectory = Path.GetDirectoryName(GlobalVar.FRZ_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.FRZ_last_save_filename);

                    string[] getFiles = new string[2];
                    getFiles[0] = targetFilename + ".svo2";
                    getFiles[1] = targetFilename + ".tar.gz";

                    if (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.FRZ_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.FRZ_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.FRZ_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.FRZ_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.FRZ_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    }
                    GlobalVar.FRZ_last_retrieved_filename = GlobalVar.FRZ_last_save_filename;
                    GlobalVar.FRZ_sVar.bRetrieve_Completed = true;

                    GlobalVar.FRZ_Retrieve_thread_on = false;
                }
                else if (loc == "CENTER_LEFT")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.CLZ_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.CLZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.CLZ_last_save_filename);
                        GlobalVar.CLZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.CLZ_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.CLZ_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.CLZ_last_save_filename);

                    string[] getFiles = new string[2];
                    getFiles[0] = targetFilename + ".svo2";
                    getFiles[1] = targetFilename + ".tar.gz";

                    if (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.CLZ_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.CLZ_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.CLZ_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.CLZ_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.CLZ_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    }
                    GlobalVar.CLZ_last_retrieved_filename = GlobalVar.CLZ_last_save_filename;
                    GlobalVar.CLZ_sVar.bRetrieve_Completed = true;

                    GlobalVar.CLZ_Retrieve_thread_on = false;
                }
                else if (loc == "CENTER_RIGHT")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.CRZ_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.CRZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.CRZ_last_save_filename);
                        GlobalVar.CRZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.CRZ_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.CRZ_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.CRZ_last_save_filename);

                    string[] getFiles = new string[2];
                    getFiles[0] = targetFilename + ".svo2";
                    getFiles[1] = targetFilename + ".tar.gz";

                    if (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.CRZ_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.CRZ_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.CRZ_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.CRZ_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.CRZ_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    }
                    GlobalVar.CRZ_last_retrieved_filename = GlobalVar.CRZ_last_save_filename;
                    GlobalVar.CRZ_sVar.bRetrieve_Completed = true;
                    GlobalVar.CRZ_Retrieve_thread_on = false;
                }

                else if (loc == "FRONT_CPS1")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.ZB1_CPS_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.ZB1_CPS_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.ZB1_CPS_last_save_filename);
                        GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.ZB1_CPS_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.ZB1_CPS_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.ZB1_CPS_last_save_filename);

                    string[] getFiles = new string[1];
                    getFiles[0] = targetFilename;// + ".svo2";
                    //getFiles[1] = targetFilename + ".tar.gz";

                    if (true)// (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.ZB1_CPS_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.ZB1_CPS_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.ZB1_CPS_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.ZB1_CPS_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.ZB1_CPS_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    //else
                    //{
                    //    DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    //}
                    GlobalVar.ZB1_CPS_last_retrieved_filename = GlobalVar.ZB1_CPS_last_save_filename;
                    GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = true;
                    GlobalVar.ZB1_CPS_Retrieve_thread_on = false;
                }
                else if (loc == "FRONT_CPS2")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.ZB2_CPS_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.ZB2_CPS_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.ZB2_CPS_last_save_filename);
                        GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.ZB2_CPS_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.ZB2_CPS_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.ZB2_CPS_last_save_filename);

                    string[] getFiles = new string[1];
                    getFiles[0] = targetFilename;// + ".svo2";
                    //getFiles[1] = targetFilename + ".tar.gz";

                    if (true)//(GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.ZB2_CPS_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.ZB2_CPS_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.ZB2_CPS_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.ZB2_CPS_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.ZB2_CPS_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    //else
                    //{
                    //    DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    //}
                    GlobalVar.ZB2_CPS_last_retrieved_filename = GlobalVar.ZB2_CPS_last_save_filename;
                    GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = true;
                    GlobalVar.ZB2_CPS_Retrieve_thread_on = false;
                }
                else if (loc == "FRONT_CPS3")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.ZB3_CPS_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.ZB3_CPS_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.ZB3_CPS_last_save_filename);
                        GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.ZB3_CPS_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.ZB3_CPS_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.ZB3_CPS_last_save_filename);

                    string[] getFiles = new string[1];
                    getFiles[0] = targetFilename;// + ".svo2";
                    //getFiles[1] = targetFilename + ".tar.gz";

                    if (true) // (GlobalVar.Enable_Save_Logs) && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.ZB3_CPS_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.ZB3_CPS_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.ZB3_CPS_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.ZB3_CPS_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.ZB3_CPS_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    //else
                    //{
                    //    DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    //}
                    GlobalVar.ZB3_CPS_last_retrieved_filename = GlobalVar.ZB3_CPS_last_save_filename;
                    GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = true;
                    GlobalVar.ZB3_CPS_Retrieve_thread_on = false;
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Error in retrieval: " + location + " , " + ex.Message);
                //if ((string)location == "FRONT_LEFT") { GlobalVar.FLZ_sVar.bRetrieve_Completed = true;  GlobalVar.FLZ_Retrieve_thread_on = false; }
                //else if ((string)location == "FRONT_RIGHT") {GlobalVar.FRZ_sVar.bRetrieve_Completed = true; GlobalVar.FRZ_Retrieve_thread_on = false; }
                //else if ((string)location == "CENTER_LEFT") {GlobalVar.CLZ_sVar.bRetrieve_Completed = true; GlobalVar.CLZ_Retrieve_thread_on = false; }
                //else if ((string)location == "CENTER_RIGHT") {GlobalVar.CRZ_sVar.bRetrieve_Completed = true; GlobalVar.CRZ_Retrieve_thread_on = false; }
                //else if ((string)location == "FRONT_CPS1") { GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB1_CPS_Retrieve_thread_on = false; }
                //else if ((string)location == "FRONT_CPS2") {GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB2_CPS_Retrieve_thread_on = false; }
                //else if ((string)location == "FRONT_CPS3") {GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB3_CPS_Retrieve_thread_on = false; }

            }
            finally
            {
                if ((string)location == "FRONT_LEFT") { GlobalVar.FLZ_sVar.bRetrieve_Completed = true; GlobalVar.FLZ_Retrieve_thread_on = false; }
                else if ((string)location == "FRONT_RIGHT") { GlobalVar.FRZ_sVar.bRetrieve_Completed = true; GlobalVar.FRZ_Retrieve_thread_on = false; }
                else if ((string)location == "CENTER_LEFT") { GlobalVar.CLZ_sVar.bRetrieve_Completed = true; GlobalVar.CLZ_Retrieve_thread_on = false; }
                else if ((string)location == "CENTER_RIGHT") { GlobalVar.CRZ_sVar.bRetrieve_Completed = true; GlobalVar.CRZ_Retrieve_thread_on = false; }
                else if ((string)location == "FRONT_CPS1") { GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB1_CPS_Retrieve_thread_on = false; }
                else if ((string)location == "FRONT_CPS2") { GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB2_CPS_Retrieve_thread_on = false; }
                else if ((string)location == "FRONT_CPS3") { GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB3_CPS_Retrieve_thread_on = false; }
            }
        }
        private static void GetFileHTTP(object location)
        {
            try
            {
                string loc = (string)location;
                if (loc == "FRONT_LEFT")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.FLZ_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.FLZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.FLZ_last_save_filename);
                        GlobalVar.FLZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.FLZ_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.FLZ_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.FLZ_last_save_filename);

                    string[] getFiles = new string[2];
                    getFiles[0] = targetFilename + ".svo2";
                    getFiles[1] = targetFilename + ".tar.gz";

                    if (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.FLZ_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.FLZ_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.FLZ_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.FLZ_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.FLZ_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    }
                    GlobalVar.FLZ_last_retrieved_filename = GlobalVar.FLZ_last_save_filename;
                    GlobalVar.FLZ_sVar.bRetrieve_Completed = true;

                    GlobalVar.FLZ_Retrieve_thread_on = false;

                }
                else if (loc == "FRONT_RIGHT")
                {

                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.FRZ_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.FRZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.FRZ_last_save_filename);
                        GlobalVar.FRZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.FRZ_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.FRZ_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.FRZ_last_save_filename);

                    string[] getFiles = new string[2];
                    getFiles[0] = targetFilename + ".svo2";
                    getFiles[1] = targetFilename + ".tar.gz";

                    if (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.FRZ_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.FRZ_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.FRZ_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.FRZ_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.FRZ_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    }
                    GlobalVar.FRZ_last_retrieved_filename = GlobalVar.FRZ_last_save_filename;
                    GlobalVar.FRZ_sVar.bRetrieve_Completed = true;

                    GlobalVar.FRZ_Retrieve_thread_on = false;
                }
                else if (loc == "CENTER_LEFT")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.CLZ_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.CLZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.CLZ_last_save_filename);
                        GlobalVar.CLZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.CLZ_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.CLZ_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.CLZ_last_save_filename);

                    string[] getFiles = new string[2];
                    getFiles[0] = targetFilename + ".svo2";
                    getFiles[1] = targetFilename + ".tar.gz";

                    if (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.CLZ_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.CLZ_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.CLZ_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.CLZ_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.CLZ_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    }
                    GlobalVar.CLZ_last_retrieved_filename = GlobalVar.CLZ_last_save_filename;
                    GlobalVar.CLZ_sVar.bRetrieve_Completed = true;

                    GlobalVar.CLZ_Retrieve_thread_on = false;
                }
                else if (loc == "CENTER_RIGHT")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.CRZ_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.CRZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.CRZ_last_save_filename);
                        GlobalVar.CRZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.CRZ_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.CRZ_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.CRZ_last_save_filename);

                    string[] getFiles = new string[2];
                    getFiles[0] = targetFilename + ".svo2";
                    getFiles[1] = targetFilename + ".tar.gz";

                    if (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.CRZ_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.CRZ_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.CRZ_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.CRZ_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.CRZ_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    }
                    GlobalVar.CRZ_last_retrieved_filename = GlobalVar.CRZ_last_save_filename;
                    GlobalVar.CRZ_sVar.bRetrieve_Completed = true;
                    GlobalVar.CRZ_Retrieve_thread_on = false;
                }

                else if (loc == "FRONT_CPS1")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.ZB1_CPS_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.ZB1_CPS_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.ZB1_CPS_last_save_filename);
                        GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.ZB1_CPS_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.ZB1_CPS_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.ZB1_CPS_last_save_filename);

                    string[] getFiles = new string[1];
                    getFiles[0] = targetFilename;// + ".svo2";
                    //getFiles[1] = targetFilename + ".tar.gz";

                    if (true)// (GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.ZB1_CPS_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.ZB1_CPS_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.ZB1_CPS_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.ZB1_CPS_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.ZB1_CPS_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    //else
                    //{
                    //    DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    //}
                    GlobalVar.ZB1_CPS_last_retrieved_filename = GlobalVar.ZB1_CPS_last_save_filename;
                    GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = true;
                    GlobalVar.ZB1_CPS_Retrieve_thread_on = false;
                }
                else if (loc == "FRONT_CPS2")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.ZB2_CPS_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.ZB2_CPS_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.ZB2_CPS_last_save_filename);
                        GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.ZB2_CPS_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.ZB2_CPS_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.ZB2_CPS_last_save_filename);

                    string[] getFiles = new string[1];
                    getFiles[0] = targetFilename;// + ".svo2";
                    //getFiles[1] = targetFilename + ".tar.gz";

                    if (true)//(GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.ZB2_CPS_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.ZB2_CPS_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.ZB2_CPS_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.ZB2_CPS_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.ZB2_CPS_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    //else
                    //{
                    //    DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    //}
                    GlobalVar.ZB2_CPS_last_retrieved_filename = GlobalVar.ZB2_CPS_last_save_filename;
                    GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = true;
                    GlobalVar.ZB2_CPS_Retrieve_thread_on = false;
                }
                else if (loc == "FRONT_CPS3")
                {
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving file: " + GlobalVar.ZB3_CPS_last_save_filename);

                    //Parse AppID here.
                    var splitData = GlobalVar.ZB3_CPS_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.ZB3_CPS_last_save_filename);
                        GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    Directory.CreateDirectory(GlobalVar.ZB3_CPS_save_path + "/" + appID);

                    WebClient client = new WebClient();
                    client.Credentials = new NetworkCredential("ftpuser", "seoho");

                    var targetDirectory = Path.GetDirectoryName(GlobalVar.ZB3_CPS_last_save_filename);
                    var targetFilename = Path.GetFileName(GlobalVar.ZB3_CPS_last_save_filename);

                    string[] getFiles = new string[1];
                    getFiles[0] = targetFilename;// + ".svo2";
                    //getFiles[1] = targetFilename + ".tar.gz";

                    if (true) // (GlobalVar.Enable_Save_Logs) && GlobalVar.ENABLE_SAVE_LOG_BIT)
                    {
                        foreach (var file in getFiles)
                        {
                            DebugTextBox.UpdateDebugWindow(location + " Retreiving from ftp://" + GlobalVar.ZB3_CPS_ip.ToString() + "/" + targetDirectory + "/" + file + "  to   " + @"" + GlobalVar.ZB3_CPS_save_path + "/" + appID + "/" + file);

                            client.DownloadFile("ftp://" + GlobalVar.ZB3_CPS_ip.ToString() + "/" + targetDirectory + "/" + file, @"" + GlobalVar.ZB3_CPS_save_path + "/" + appID + "/" + file);

                            //Check if file exists
                            if (File.Exists(GlobalVar.ZB3_CPS_save_path + "/" + appID + "/" + file))
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                            }
                        }
                    }
                    //else
                    //{
                    //    DebugTextBox.UpdateDebugWindow(location + " Skipping file retrieval as Enable_Save_Logs is false. No files will be retrieved.");
                    //}
                    GlobalVar.ZB3_CPS_last_retrieved_filename = GlobalVar.ZB3_CPS_last_save_filename;
                    GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = true;
                    GlobalVar.ZB3_CPS_Retrieve_thread_on = false;
                }
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Error in retrieval: " + location + " , " + ex.Message);
                //if ((string)location == "FRONT_LEFT") { GlobalVar.FLZ_sVar.bRetrieve_Completed = true;  GlobalVar.FLZ_Retrieve_thread_on = false; }
                //else if ((string)location == "FRONT_RIGHT") {GlobalVar.FRZ_sVar.bRetrieve_Completed = true; GlobalVar.FRZ_Retrieve_thread_on = false; }
                //else if ((string)location == "CENTER_LEFT") {GlobalVar.CLZ_sVar.bRetrieve_Completed = true; GlobalVar.CLZ_Retrieve_thread_on = false; }
                //else if ((string)location == "CENTER_RIGHT") {GlobalVar.CRZ_sVar.bRetrieve_Completed = true; GlobalVar.CRZ_Retrieve_thread_on = false; }
                //else if ((string)location == "FRONT_CPS1") { GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB1_CPS_Retrieve_thread_on = false; }
                //else if ((string)location == "FRONT_CPS2") {GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB2_CPS_Retrieve_thread_on = false; }
                //else if ((string)location == "FRONT_CPS3") {GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB3_CPS_Retrieve_thread_on = false; }

            }
            finally
            {
                if ((string)location == "FRONT_LEFT") { GlobalVar.FLZ_sVar.bRetrieve_Completed = true; GlobalVar.FLZ_Retrieve_thread_on = false; }
                else if ((string)location == "FRONT_RIGHT") { GlobalVar.FRZ_sVar.bRetrieve_Completed = true; GlobalVar.FRZ_Retrieve_thread_on = false; }
                else if ((string)location == "CENTER_LEFT") { GlobalVar.CLZ_sVar.bRetrieve_Completed = true; GlobalVar.CLZ_Retrieve_thread_on = false; }
                else if ((string)location == "CENTER_RIGHT") { GlobalVar.CRZ_sVar.bRetrieve_Completed = true; GlobalVar.CRZ_Retrieve_thread_on = false; }
                else if ((string)location == "FRONT_CPS1") { GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB1_CPS_Retrieve_thread_on = false; }
                else if ((string)location == "FRONT_CPS2") { GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB2_CPS_Retrieve_thread_on = false; }
                else if ((string)location == "FRONT_CPS3") { GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = true; GlobalVar.ZB3_CPS_Retrieve_thread_on = false; }
            }
        }

        public static bool FLZ_Data_Retrieve_Thread_Running = false;
        public static bool FRZ_Data_Retrieve_Thread_Running = false;
        public static bool CLZ_Data_Retrieve_Thread_Running = false;
        public static bool CRZ_Data_Retrieve_Thread_Running = false;

        private static void GetDirectorySCP(object location)
        {
            string loc = (string)location;
            FtpWebRequest request = null;
            try
            {
                if (loc == "FRONT_LEFT")
                {
                    FLZ_Data_Retrieve_Thread_Running = true;
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving from directory: " + GlobalVar.FLZ_last_save_filename);

                    //parse app index.
                    var splitData = GlobalVar.FLZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.FLZ_last_save_filename);
                        GlobalVar.FLZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    string ftpUrl = "ftp://" + GlobalVar.FLZ_ip.ToString() + "/" + GlobalVar.FLZ_last_save_filename;
                    DebugTextBox.UpdateDebugWindow(loc + " ftpURL: " + ftpUrl);
                    string username = "ftpuser";
                    string password = "seoho";

                    request = (FtpWebRequest)WebRequest.Create(ftpUrl);
                    request.Method = WebRequestMethods.Ftp.ListDirectory;
                    request.Credentials = new NetworkCredential(username, password);
                    request.UsePassive = true;

                    using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
                    using (Stream responseStream = response.GetResponseStream())
                    using (StreamReader reader = new StreamReader(responseStream))
                    {
                        while (!reader.EndOfStream)
                        {
                            string file = reader.ReadLine();
                            DebugTextBox.UpdateDebugWindow(loc + " Found file: " + file);

                            string f = Path.GetFileName(file);

                            string fileUrl = ftpUrl + "/" + f;
                            string localPath = GlobalVar.FLZ_save_path;

                            //split by appID.
                            localPath += "/" + appID;
                            Directory.CreateDirectory(localPath);

                            if (f.Contains(".svo2")) localPath += "/DATA"; 
                            else localPath += "/JOBLOG";
                            
                            Directory.CreateDirectory(localPath);
                            localPath += "/" + f;

                            DebugTextBox.UpdateDebugWindow(loc + " Retreiving from " + fileUrl + "  to   " + localPath);

                            using (WebClient client = new WebClient())
                            {
                                client.Credentials = new NetworkCredential(username, password);
                                client.DownloadFile(fileUrl, localPath);
                            }

                            //Check if file exists
                            if (File.Exists(localPath))
                            {
                                DebugTextBox.UpdateDebugWindow(loc + " Success in retrieval");
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow(loc + " Failed in retrieval");
                            }
                        }
                    }
                    GlobalVar.FLZ_sVar.bRetrieve_Completed = true;
                }
                else if (loc == "FRONT_RIGHT")
                {
                    FRZ_Data_Retrieve_Thread_Running = true;
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving from directory: " + GlobalVar.FRZ_last_save_filename);

                    //parse app index.
                    var splitData = GlobalVar.FRZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + "Error in parsing appID from path: " + GlobalVar.FRZ_last_save_filename);
                        GlobalVar.FRZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    string ftpUrl = "ftp://" + GlobalVar.FRZ_ip.ToString() + "/" + GlobalVar.FRZ_last_save_filename;
                    DebugTextBox.UpdateDebugWindow(loc + " ftpURL: " + ftpUrl);
                    string username = "ftpuser";
                    string password = "seoho";

                    request = (FtpWebRequest)WebRequest.Create(ftpUrl);
                    request.Method = WebRequestMethods.Ftp.ListDirectory;
                    request.Credentials = new NetworkCredential(username, password);
                    request.UsePassive = true;

                    using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
                    using (Stream responseStream = response.GetResponseStream())
                    using (StreamReader reader = new StreamReader(responseStream))
                    {
                        while (!reader.EndOfStream)
                        {
                            try
                            {
                                string file = reader.ReadLine();
                                DebugTextBox.UpdateDebugWindow(loc + " Found file: " + file);

                                string f = Path.GetFileName(file);

                                string fileUrl = ftpUrl + "/" + f;
                                string localPath = GlobalVar.FRZ_save_path;

                                //split by appID.
                                localPath += "/" + appID;
                                Directory.CreateDirectory(localPath);

                                if (f.Contains(".svo2")) localPath += "/DATA";
                                else localPath += "/JOBLOG";

                                Directory.CreateDirectory(localPath);
                                localPath += "/" + f;

                                DebugTextBox.UpdateDebugWindow(loc + " Retreiving from " + fileUrl + "  to   " + localPath);

                                using (WebClient client = new WebClient())
                                {
                                    client.Credentials = new NetworkCredential(username, password);
                                    client.DownloadFile(fileUrl, localPath);
                                }

                                //Check if file exists
                                if (File.Exists(localPath))
                                {
                                    DebugTextBox.UpdateDebugWindow(loc + " Success in retrieval");
                                }
                            }
                            catch (Exception ex)
                            {
                                DebugTextBox.UpdateDebugWindow(loc + $" Exception on retrieving retrieve file. {ex.Message};{ex.StackTrace}");
                                break;
                            }
                        }
                    }
                    GlobalVar.FRZ_sVar.bRetrieve_Completed = true;
                }
                else if (loc == "CENTER_LEFT")
                {
                    CLZ_Data_Retrieve_Thread_Running = true;
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving from directory: " + GlobalVar.CLZ_last_save_filename);

                    //parse app index.
                    var splitData = GlobalVar.CLZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.CLZ_last_save_filename);
                        GlobalVar.CLZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    string ftpUrl = "ftp://" + GlobalVar.CLZ_ip.ToString() + "/" + GlobalVar.CLZ_last_save_filename;
                    string username = "ftpuser";
                    string password = "seoho";

                    request = (FtpWebRequest)WebRequest.Create(ftpUrl);
                    request.Method = WebRequestMethods.Ftp.ListDirectory;
                    request.Credentials = new NetworkCredential(username, password);

                    using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
                    using (Stream responseStream = response.GetResponseStream())
                    using (StreamReader reader = new StreamReader(responseStream))
                    {
                        while (!reader.EndOfStream)
                        {
                            string file = reader.ReadLine();
                            DebugTextBox.UpdateDebugWindow(loc + " Found file: " + file);

                            string f = Path.GetFileName(file);

                            string fileUrl = ftpUrl + "/" + f;
                            string localPath = GlobalVar.CLZ_save_path;

                            //split by appID.
                            localPath += "/" + appID;
                            Directory.CreateDirectory(localPath);

                            if (f.Contains(".svo2")) localPath += "/DATA";
                            else localPath += "/JOBLOG";

                            Directory.CreateDirectory(localPath);
                            localPath += "/" + f;

                            DebugTextBox.UpdateDebugWindow(loc + " Retreiving from " + fileUrl + "  to   " + localPath);

                            using (WebClient client = new WebClient())
                            {
                                client.Credentials = new NetworkCredential(username, password);
                                client.DownloadFile(fileUrl, localPath);
                            }

                            //Check if file exists
                            if (File.Exists(localPath))
                            {
                                DebugTextBox.UpdateDebugWindow(loc + " Success in retrieval");
                            }
                        }
                    }
                    GlobalVar.CLZ_sVar.bRetrieve_Completed = true;
                }
                else if (loc == "CENTER_RIGHT")
                {
                    CRZ_Data_Retrieve_Thread_Running = true;
                    DebugTextBox.UpdateDebugWindow(loc + " Retrieving from directory: " + GlobalVar.CRZ_last_save_filename);

                    //parse app index.
                    var splitData = GlobalVar.CRZ_last_save_filename.Split('/');
                    if (splitData.Length < 5)
                    {
                        DebugTextBox.UpdateDebugWindow(loc + " Error in parsing appID from path: " + GlobalVar.CRZ_last_save_filename);
                        GlobalVar.CRZ_sVar.bRetrieve_Completed = true;
                        return;
                    }
                    var appID = splitData[4];
                    DebugTextBox.UpdateDebugWindow(loc + " AppID: " + appID);

                    string ftpUrl = "ftp://" + GlobalVar.CRZ_ip.ToString() + "/" + GlobalVar.CRZ_last_save_filename;
                    string username = "ftpuser";
                    string password = "seoho";

                    request = (FtpWebRequest)WebRequest.Create(ftpUrl);
                    request.Method = WebRequestMethods.Ftp.ListDirectory;
                    request.Credentials = new NetworkCredential(username, password);

                    using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
                    using (Stream responseStream = response.GetResponseStream())
                    using (StreamReader reader = new StreamReader(responseStream))
                    {
                        while (!reader.EndOfStream)
                        {
                            string file = reader.ReadLine();
                            DebugTextBox.UpdateDebugWindow(loc + " Found file: " + file);

                            string f = Path.GetFileName(file);

                            string fileUrl = ftpUrl + "/" + f;
                            string localPath = GlobalVar.CRZ_save_path;

                            //split by appID.
                            localPath += "/" + appID;
                            Directory.CreateDirectory(localPath);

                            if (f.Contains(".svo2")) localPath += "/DATA";
                            else localPath += "/JOBLOG";

                            Directory.CreateDirectory(localPath);
                            localPath += "/" + f;

                            DebugTextBox.UpdateDebugWindow(loc + " Retreiving from " + fileUrl + "  to   " + localPath);

                            using (WebClient client = new WebClient())
                            {
                                client.Credentials = new NetworkCredential(username, password);
                                client.DownloadFile(fileUrl, localPath);
                            }

                            //Check if file exists
                            if (File.Exists(localPath))
                            {
                                DebugTextBox.UpdateDebugWindow(loc + " Success in retrieval");
                            }
                        }
                    }
                    GlobalVar.CRZ_sVar.bRetrieve_Completed = true;
                }
            }
            catch (WebException ex)
            {
                DebugTextBox.UpdateDebugWindow(loc + " WebException caught!");
                DebugTextBox.UpdateDebugWindow(loc + " Message: " + ex.Message);
                DebugTextBox.UpdateDebugWindow(loc + " Status: " + ex.Status.ToString());

                if (ex.Response is FtpWebResponse ftpResponse)
                {
                    DebugTextBox.UpdateDebugWindow(loc + " FTP Status: " + ftpResponse.StatusCode.ToString());
                    DebugTextBox.UpdateDebugWindow(loc + " FTP Description: " + ftpResponse.StatusDescription.ToString());
                }

                if (request != null)
                {
                    request.Abort();
                    DebugTextBox.UpdateDebugWindow(loc + "Request aborted.");
                }

                return;
                
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Error in retrieval: " + loc + " , " + ex.Message);

                if (request != null)
                {
                    request.Abort();
                    DebugTextBox.UpdateDebugWindow(loc + "Request aborted.");
                }

                return;
            }
            finally
            {
                if ((string)loc == "FRONT_LEFT") { GlobalVar.FLZ_sVar.bRetrieve_Completed = true; FLZ_Data_Retrieve_Thread_Running = false; }
                else if ((string)loc == "FRONT_RIGHT") { GlobalVar.FRZ_sVar.bRetrieve_Completed = true; FRZ_Data_Retrieve_Thread_Running = false; }
                else if ((string)loc == "CENTER_LEFT") { GlobalVar.CLZ_sVar.bRetrieve_Completed = true; CLZ_Data_Retrieve_Thread_Running = false; }
                else if ((string)loc == "CENTER_RIGHT") { GlobalVar.CRZ_sVar.bRetrieve_Completed = true; CRZ_Data_Retrieve_Thread_Running = false; }

                DebugTextBox.UpdateDebugWindow(loc + " Retrieval thread terminated");
            }
        }

        private DateTime LaneStatusUpdate_Interval = DateTime.Now;
        private DateTime HeartBeatCheck_Interval = DateTime.Now;
        private void LaneStatusUpdate()
        {
            var tStart = DateTime.Now;

            //For Lane 1.
            {
                int index = 0;
                int lnum = 1;

                if (ZB1_CPS_Client != null)
                {
                    if (!GlobalVar.ZB1_CPS_Disconnect_Signal)
                    {
                        if (GlobalVar.ZB1_CPS_ZB_Num == 1)
                        {
                            //Reference only Left results.
                            string refZB = "ZedBox1";
                            //Updating Occupancy Status. Sets : true, false
                            //2026.01.09 -- Only Reference occupancy results after valid output (either empty or occupied).
                            if (GlobalVar.ZB1_CPS_sVar.bValid_Occupancy_Result_Left)
                            {
                                if (GlobalVar.ZB1_CPS_sVar.bOccupied_Left != GlobalVar.ZB1_CPS_sVar.bEmpty_Left)
                                {
                                    //Empty -> Occupied OR Occupied -> Empty
                                    if (GlobalVar.ZB1_CPS_sVar.bOccupied_Left != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB1_CPS_sVar.bOccupied_Left)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else //Empty -- reset all.
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB1_CPS_sVar.bOccupied_Left;
                                    }                                
                                }
                            }
                        }
                        else if (GlobalVar.ZB1_CPS_ZB_Num == 2)
                        {
                            //Refernce only Right results.
                            string refZB = "ZedBox2";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB1_CPS_sVar.bValid_Occupancy_Result_Right)
                            {
                                if (GlobalVar.ZB1_CPS_sVar.bOccupied_Right != GlobalVar.ZB1_CPS_sVar.bEmpty_Right)
                                {
                                    if (GlobalVar.ZB1_CPS_sVar.bOccupied_Right != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB1_CPS_sVar.bOccupied_Right)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB1_CPS_sVar.bOccupied_Right;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            //For Lane 2.
            {
                int index = 1;
                int lnum = 2;
                if (ZB1_CPS_Client != null)
                {
                    if (!GlobalVar.ZB1_CPS_Disconnect_Signal)
                    {
                        if (GlobalVar.ZB1_CPS_ZB_Num == 2)
                        {
                            //Reference only Left results.
                            string refZB = "ZedBox2";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB1_CPS_sVar.bValid_Occupancy_Result_Left)
                            {
                                if (GlobalVar.ZB1_CPS_sVar.bOccupied_Left != GlobalVar.ZB1_CPS_sVar.bEmpty_Left)
                                {
                                    if (GlobalVar.ZB1_CPS_sVar.bOccupied_Left != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB1_CPS_sVar.bOccupied_Left)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB1_CPS_sVar.bOccupied_Left;
                                    }
                                }
                            }
                        }
                        else if (GlobalVar.ZB1_CPS_ZB_Num == 3)
                        {
                            //Refernce only Right results.
                            string refZB = "ZedBox3";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB1_CPS_sVar.bValid_Occupancy_Result_Right)
                            {
                                if (GlobalVar.ZB1_CPS_sVar.bOccupied_Right != GlobalVar.ZB1_CPS_sVar.bEmpty_Right)
                                {
                                    if (GlobalVar.ZB1_CPS_sVar.bOccupied_Right != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB1_CPS_sVar.bOccupied_Right)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB1_CPS_sVar.bOccupied_Right;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            //For Lane 3.
            {
                int index = 2;
                int lnum = 3;
                if (ZB2_CPS_Client != null)
                {
                    if (!GlobalVar.ZB2_CPS_Disconnect_Signal)
                    {
                        if (GlobalVar.ZB2_CPS_ZB_Num == 3)
                        {
                            //Reference only Left results.
                            string refZB = "ZedBox3";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB2_CPS_sVar.bValid_Occupancy_Result_Left)
                            {
                                if (GlobalVar.ZB2_CPS_sVar.bOccupied_Left != GlobalVar.ZB2_CPS_sVar.bEmpty_Left)
                                {
                                    if (GlobalVar.ZB2_CPS_sVar.bOccupied_Left != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB2_CPS_sVar.bOccupied_Left)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB2_CPS_sVar.bOccupied_Left;
                                    }
                                }
                            }
                        }
                        else if (GlobalVar.ZB2_CPS_ZB_Num == 4)
                        {
                            //Refernce only Right results.
                            string refZB = "ZedBox4";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB2_CPS_sVar.bValid_Occupancy_Result_Right)
                            {
                                if (GlobalVar.ZB2_CPS_sVar.bOccupied_Right != GlobalVar.ZB2_CPS_sVar.bEmpty_Right)
                                {
                                    if (GlobalVar.ZB2_CPS_sVar.bOccupied_Right != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB2_CPS_sVar.bOccupied_Right)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB2_CPS_sVar.bOccupied_Right;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            //For Lane 4.
            {
                int index = 3;
                int lnum = 4;
                if (ZB2_CPS_Client != null)
                {
                    if (!GlobalVar.ZB2_CPS_Disconnect_Signal)
                    {
                        if (GlobalVar.ZB2_CPS_ZB_Num == 4)
                        {
                            //Reference only Left results.
                            string refZB = "ZedBox4";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB2_CPS_sVar.bValid_Occupancy_Result_Left)
                            {
                                if (GlobalVar.ZB2_CPS_sVar.bOccupied_Left != GlobalVar.ZB2_CPS_sVar.bEmpty_Left)
                                {
                                    if (GlobalVar.ZB2_CPS_sVar.bOccupied_Left != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB2_CPS_sVar.bOccupied_Left)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB2_CPS_sVar.bOccupied_Left;
                                    }
                                }
                            }
                        }
                        else if (GlobalVar.ZB2_CPS_ZB_Num == 5)
                        {
                            //Refernce only Right results.
                            string refZB = "ZedBox5";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB2_CPS_sVar.bValid_Occupancy_Result_Right)
                            {
                                if (GlobalVar.ZB2_CPS_sVar.bOccupied_Right != GlobalVar.ZB2_CPS_sVar.bEmpty_Right)
                                {
                                    if (GlobalVar.ZB2_CPS_sVar.bOccupied_Right != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB2_CPS_sVar.bOccupied_Right)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB2_CPS_sVar.bOccupied_Right;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            //For Lane 5.
            {
                int index = 4;
                int lnum = 5;
                if (ZB3_CPS_Client != null)
                {
                    if (!GlobalVar.ZB3_CPS_Disconnect_Signal)
                    {
                        if (GlobalVar.ZB3_CPS_ZB_Num == 5)
                        {
                            //Reference only Left results.
                            string refZB = "ZedBox5";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB3_CPS_sVar.bValid_Occupancy_Result_Left)
                            {
                                if (GlobalVar.ZB3_CPS_sVar.bOccupied_Left != GlobalVar.ZB3_CPS_sVar.bEmpty_Left)
                                {
                                    if (GlobalVar.ZB3_CPS_sVar.bOccupied_Left != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB3_CPS_sVar.bOccupied_Left)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB3_CPS_sVar.bOccupied_Left;
                                    }
                                }
                            }
                        }
                        else if (GlobalVar.ZB3_CPS_ZB_Num == 6)
                        {
                            //Refernce only Right results.
                            string refZB = "ZedBox6";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB3_CPS_sVar.bValid_Occupancy_Result_Right)
                            {
                                if (GlobalVar.ZB3_CPS_sVar.bOccupied_Right != GlobalVar.ZB3_CPS_sVar.bEmpty_Right)
                                {
                                    if (GlobalVar.ZB3_CPS_sVar.bOccupied_Right != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB3_CPS_sVar.bOccupied_Right)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB3_CPS_sVar.bOccupied_Right;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            //For Lane 6.
            {
                int index = 5;
                int lnum = 6;
                if (ZB3_CPS_Client != null)
                {
                    if (!GlobalVar.ZB3_CPS_Disconnect_Signal)
                    {
                        if (GlobalVar.ZB3_CPS_ZB_Num == 6)
                        {
                            //Reference only Left results.
                            string refZB = "ZedBox6";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB3_CPS_sVar.bValid_Occupancy_Result_Left)
                            { 
                                if (GlobalVar.ZB3_CPS_sVar.bOccupied_Left != GlobalVar.ZB3_CPS_sVar.bEmpty_Left)
                                {
                                    if (GlobalVar.ZB3_CPS_sVar.bOccupied_Left != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB3_CPS_sVar.bOccupied_Left)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB3_CPS_sVar.bOccupied_Left;
                                    }
                                }
                            }
                        }
                        else if (GlobalVar.ZB3_CPS_ZB_Num == 7)
                        {
                            //Refernce only Right results.
                            string refZB = "ZedBox7";
                            //Updating Occupancy Status. Sets : true, false
                            if (GlobalVar.ZB3_CPS_sVar.bValid_Occupancy_Result_Right)
                            {
                                if (GlobalVar.ZB3_CPS_sVar.bOccupied_Right != GlobalVar.ZB3_CPS_sVar.bEmpty_Right)
                                {
                                    if (GlobalVar.ZB3_CPS_sVar.bOccupied_Right != GlobalVar.lane_status[index].bOccupied)
                                    {
                                        if (GlobalVar.ZB3_CPS_sVar.bOccupied_Right)
                                        {
                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Occupied");

                                            if (!GlobalVar.CPS_Lane_Enable[index])
                                            {
                                                GlobalVar.lane_status[index].bCPS_Running = true;
                                                GlobalVar.lane_status[index].bCPS_Performed = false;
                                                GlobalVar.CPS_Lane_Enable[index] = true;
                                                GlobalVar.CPS_Lane_Reset[index] = false;
                                                DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " CPS Running Start!");
                                            }
                                        }
                                        else
                                        {
                                            GlobalVar.lane_status[index].cps_reset();

                                            GlobalVar.CPS_Lane_Enable[index] = false;
                                            GlobalVar.CPS_Lane_Completed[index] = false;
                                            GlobalVar.CPS_Lane_Reset[index] = true;

                                            DebugTextBox.UpdateDebugWindow(refZB + " Lane " + lnum + " Empty -- Reset CPS");
                                        }

                                        GlobalVar.lane_status[index].bOccupied = GlobalVar.ZB3_CPS_sVar.bOccupied_Right;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            var Elapsed = DateTime.Now - tStart;
            if (Elapsed.TotalMilliseconds > 100)
            {
                DebugTextBox.UpdateDebugWindow("LaneStatus Update Took " + Elapsed.TotalMilliseconds.ToString("F2") + " ms");
            }
        }

        private void Display_Timer_Tick(object sender, EventArgs e)
        {
            try
            {
                delegate_Time Time_Display = delegate ()
                {

                    lbl_Current_Time.Text = DateTime.Now.ToString(formatString2);

                    if (tabControl.SelectedTab == tabIOList)
                    {
                        IOListViewer.UpdateValue(DataValue1, "SCIMSAddr", "OffsetValue", "DataType", "Remark");
                    }
                }; this.Invoke(Time_Display);

                this.Invoke(new Action(() =>
                {

                    for (int i = 0; i < 6; i++)
                    {
                        GlobalVar.Lane_Occupied[i] = GlobalVar.lane_status[i].bOccupied;

                        //GlobalVar.lane_status[i].bJob_Running = GlobalVar.Job_Lane_Running[i];
                        //GlobalVar.lane_status[i].bJob_Performed = GlobalVar.Job_Lane_Completed[i];

                        if (i == 0)
                        {
                            rbLane1_Occupied.Checked = GlobalVar.lane_status[i].bOccupied;
                            rbLane1_CPS_Running.Checked = GlobalVar.lane_status[i].bCPS_Running;
                            rbLane1_Job_Running.Checked = GlobalVar.lane_status[i].bJob_Running;
                            rbLane1_CPS_Done.Checked = GlobalVar.lane_status[i].bCPS_Performed;
                            rbLane1_Job_Done.Checked = GlobalVar.lane_status[i].bJob_Performed;
                        }
                        else if (i == 1)
                        {
                            rbLane2_Occupied.Checked = GlobalVar.lane_status[i].bOccupied;
                            rbLane2_CPS_Running.Checked = GlobalVar.lane_status[i].bCPS_Running;
                            rbLane2_Job_Running.Checked = GlobalVar.lane_status[i].bJob_Running;
                            rbLane2_CPS_Done.Checked = GlobalVar.lane_status[i].bCPS_Performed;
                            rbLane2_Job_Done.Checked = GlobalVar.lane_status[i].bJob_Performed;
                        }
                        else if (i == 2)
                        {
                            rbLane3_Occupied.Checked = GlobalVar.lane_status[i].bOccupied;
                            rbLane3_CPS_Running.Checked = GlobalVar.lane_status[i].bCPS_Running;
                            rbLane3_Job_Running.Checked = GlobalVar.lane_status[i].bJob_Running;
                            rbLane3_CPS_Done.Checked = GlobalVar.lane_status[i].bCPS_Performed;
                            rbLane3_Job_Done.Checked = GlobalVar.lane_status[i].bJob_Performed;
                        }
                        else if (i == 3)
                        {
                            rbLane4_Occupied.Checked = GlobalVar.lane_status[i].bOccupied;
                            rbLane4_CPS_Running.Checked = GlobalVar.lane_status[i].bCPS_Running;
                            rbLane4_Job_Running.Checked = GlobalVar.lane_status[i].bJob_Running;
                            rbLane4_CPS_Done.Checked = GlobalVar.lane_status[i].bCPS_Performed;
                            rbLane4_Job_Done.Checked = GlobalVar.lane_status[i].bJob_Performed;
                        }
                        else if (i == 4)
                        {
                            rbLane5_Occupied.Checked = GlobalVar.lane_status[i].bOccupied;
                            rbLane5_CPS_Running.Checked = GlobalVar.lane_status[i].bCPS_Running;
                            rbLane5_Job_Running.Checked = GlobalVar.lane_status[i].bJob_Running;
                            rbLane5_CPS_Done.Checked = GlobalVar.lane_status[i].bCPS_Performed;
                            rbLane5_Job_Done.Checked = GlobalVar.lane_status[i].bJob_Performed;
                        }
                        else if (i == 5)
                        {
                            rbLane6_Occupied.Checked = GlobalVar.lane_status[i].bOccupied;
                            rbLane6_CPS_Running.Checked = GlobalVar.lane_status[i].bCPS_Running;
                            rbLane6_Job_Running.Checked = GlobalVar.lane_status[i].bJob_Running;
                            rbLane6_CPS_Done.Checked = GlobalVar.lane_status[i].bCPS_Performed;
                            rbLane6_Job_Done.Checked = GlobalVar.lane_status[i].bJob_Performed;
                        }
                    }
                }));

                string temp_val1 = "-1";
                if (GlobalVar.ZB1_CPS_Enable)
                {
                    temp_val1 = GlobalVar.ZB1_CPS_ZB_Num.ToString();
                }
                if (txtZB_CPS1.InvokeRequired)
                {
                    txtZB_CPS1.Invoke(new Action(() =>
                    {
                        txtZB_CPS1.Text = temp_val1;
                    }));
                }
                else
                {
                    txtZB_CPS1.Text = temp_val1;
                }

                string temp_val2 = "-1";
                if (GlobalVar.ZB2_CPS_Enable)
                {
                    temp_val2 = GlobalVar.ZB2_CPS_ZB_Num.ToString();
                }
                if (txtZB_CPS2.InvokeRequired)
                {
                    txtZB_CPS2.Invoke(new Action(() =>
                    {
                        txtZB_CPS2.Text = temp_val2;
                    }));
                }
                else
                {
                    txtZB_CPS2.Text = temp_val2;
                }

                string temp_val3 = "-1";
                if (GlobalVar.ZB3_CPS_Enable)
                {
                    temp_val3 = GlobalVar.ZB3_CPS_ZB_Num.ToString();
                }
                if (txtZB_CPS3.InvokeRequired)
                {
                    txtZB_CPS3.Invoke(new Action(() =>
                    {
                        txtZB_CPS3.Text = temp_val3;
                    }));
                }
                else
                {
                    txtZB_CPS3.Text = temp_val3;
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("GetImage1_Tick Error ] " + ex.StackTrace + "\r\n" + ex.Message + "\r\n" + ex.Source);
            }
        }
        private void Event_Timer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (GlobalVar.Reconnection_Delay.AddSeconds(3) < DateTime.Now)
                {

                    if (GlobalVar.FLZ_Enable && GlobalVar.FLZ_ip != null) FLZ_ConnectionCheck();
                    if (GlobalVar.FRZ_Enable && GlobalVar.FRZ_ip != null) FRZ_ConnectionCheck();
                    if (GlobalVar.CLZ_Enable && GlobalVar.CLZ_ip != null) CLZ_ConnectionCheck();
                    //if (GlobalVar.CRZ_Enable && GlobalVar.CRZ_ip != null) CRZ_ConnectionCheck();

                    if (GlobalVar.RLT_Enable) RLT_ConnectionCheck();
                    if (GlobalVar.RRT_Enable) RRT_ConnectionCheck();

                    if (GlobalVar.CLODS_Enable) CLODS_ConnectionCheck();

                    //for now disabled.
                    if (GlobalVar.CPS_Enable) CPS_ConnectionCheck();

                    if (GlobalVar.ZB1_CPS_Enable && GlobalVar.ZB1_CPS_ip != null) ZB1_CPS_ConnectionCheck();
                    if (GlobalVar.ZB2_CPS_Enable && GlobalVar.ZB2_CPS_ip != null) ZB2_CPS_ConnectionCheck();
                    if (GlobalVar.ZB3_CPS_Enable && GlobalVar.ZB3_CPS_ip != null) ZB3_CPS_ConnectionCheck();

                    //PLC connection.
                    ConnectionCheck();

                    GlobalVar.Reconnection_Delay = DateTime.Now;
                }

                if (GlobalVar.PLCData_Send.AddMilliseconds(GlobalVar.nInterval_Send) < DateTime.Now && Socket_PLC != null)
                {
                    DataSetup();
                    if (Socket_PLC.Connected && SckSConnected)
                    {
                        Send_data();
                        GlobalVar.PLCData_Send = DateTime.Now;
                    }
                }

                if (LaneStatusUpdate_Interval.AddMilliseconds(200) < DateTime.Now)
                {
                    //Update Lane Status
                    LaneStatusUpdate();
                    LaneStatusUpdate_Interval = DateTime.Now;
                }

                if (HeartBeatCheck_Interval.AddMilliseconds(500) < DateTime.Now)
                {
                    if (CPS_Client != null)
                    {
                        if (CPS_Client.Connected)
                        {
                            bool valid = HeartBeat_Check_CPS();
                            if (!valid) GlobalVar.heartbeat_fault_counter_CPS++;
                            else
                            {
                                GlobalVar.heartbeat_fault_counter_CPS = 0;
                                GlobalVar.HeartBeat_Fault_CPS = false;
                            }

                            if (GlobalVar.heartbeat_fault_counter_CPS > 3 && !GlobalVar.HeartBeat_Fault_CPS)
                            {
                                GlobalVar.HeartBeat_Fault_CPS = true;
                                DebugTextBox.UpdateDebugWindow("CPS Heartbeat fault!");
                            }
                        }
                    }

                    HeartBeatCheck_Interval = DateTime.Now;
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Event Timer error: " + ex.Message);
            }
        }
        private void tmrService_Tick(object sender, EventArgs e)
        {
            try
            {
                if (GlobalVar.Reconnection_Delay.AddSeconds(5) < DateTime.Now)
                {

                    if (GlobalVar.FLZ_Enable && GlobalVar.FLZ_ip != null) FLZ_ConnectionCheck();
                    if (GlobalVar.FRZ_Enable && GlobalVar.FRZ_ip != null) FRZ_ConnectionCheck();
                    if (GlobalVar.CLZ_Enable && GlobalVar.CLZ_ip != null) CLZ_ConnectionCheck();
                    //if (GlobalVar.CRZ_Enable && GlobalVar.CRZ_ip != null) CRZ_ConnectionCheck();

                    if (GlobalVar.RLT_Enable) RLT_ConnectionCheck();
                    if (GlobalVar.RRT_Enable) RRT_ConnectionCheck();

                    if (GlobalVar.CLODS_Enable) CLODS_ConnectionCheck();

                    //for now disabled.
                    if (GlobalVar.CPS_Enable)
                    {
                        CPS_ConnectionCheck();
                        GlobalVar.CPS_worker.EnsureRunning();
                    }

                    if (GlobalVar.ZB1_CPS_Enable && GlobalVar.ZB1_CPS_ip != null) ZB1_CPS_ConnectionCheck();
                    if (GlobalVar.ZB2_CPS_Enable && GlobalVar.ZB2_CPS_ip != null) ZB2_CPS_ConnectionCheck();
                    if (GlobalVar.ZB3_CPS_Enable && GlobalVar.ZB3_CPS_ip != null) ZB3_CPS_ConnectionCheck();

                    //PLC connection.
                    ConnectionCheck();

                    GlobalVar.Reconnection_Delay = DateTime.Now;
                }

                if (GlobalVar.PLCData_Send.AddMilliseconds(GlobalVar.nInterval_Send) < DateTime.Now && Socket_PLC != null)
                {
                    DataSetup();
                    if (Socket_PLC.Connected && SckSConnected)
                    {
                        Send_data();
                        GlobalVar.PLCData_Send = DateTime.Now;
                    }
                }

                if (LaneStatusUpdate_Interval.AddMilliseconds(500) < DateTime.Now)
                {
                    //Update Lane Status
                    LaneStatusUpdate();
                    LaneStatusUpdate_Interval = DateTime.Now;
                }

                if (HeartBeatCheck_Interval.AddMilliseconds(500) < DateTime.Now)
                {
                    if (CPS_Client != null)
                    {
                        if (CPS_Client.Connected)
                        {
                            bool valid = HeartBeat_Check_CPS();
                            if (!valid) GlobalVar.heartbeat_fault_counter_CPS++;
                            else
                            {
                                GlobalVar.heartbeat_fault_counter_CPS = 0;
                                GlobalVar.HeartBeat_Fault_CPS = false;
                            }

                            if (GlobalVar.heartbeat_fault_counter_CPS > 3 && !GlobalVar.HeartBeat_Fault_CPS)
                            {
                                GlobalVar.HeartBeat_Fault_CPS = true;
                                DebugTextBox.UpdateDebugWindow("CPS Heartbeat fault!");
                            }
                        }
                    }

                    HeartBeatCheck_Interval = DateTime.Now;
                }
              
            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("TmrService error: " + ex.Message);
            }
        }

        private void start_tmini(bool isLeft)
        {
            //string filepath = "G:\\0.Programs\\DGT\\LTSP_TMini\\sick_visionary_cpp_samples_onnx121\\build\\Release\\Visionary T-Mini_v1.0.exe";
            string filepath = GlobalVar.TMINI_LEFT_PATH;
            if (!isLeft) filepath = GlobalVar.TMINI_RIGHT_PATH;

            DebugTextBox.UpdateDebugWindow("Starting TMini Path: " + filepath);

            var startInfo = new ProcessStartInfo
            {
                FileName = filepath,
                //Arguments = "arg1 arg2", // Replace with your arguments
                UseShellExecute = true,
                RedirectStandardOutput = false,
                RedirectStandardError = false,
                CreateNoWindow = false
            };

            var process = Process.Start(startInfo);
        }

        bool zedbox_switch_needed = false;
        public void DataSetup()
        {
            var tStart = DateTime.Now;
            try
            {
                //DBW 0 ~ DBW 6
                short Heartbeat_Echo = (short)IOItems.GetValue(IOList, "Re_Heartbeat");
                IOItems.SetValue(IOList, "Se_Heartbeat_Echo", (short)Heartbeat_Echo);

                IOItems.SetValue(IOList, "Se_FLZ_model_loaded", (bool)GlobalVar.FLZ_sVar.bModelLoaded);
                IOItems.SetValue(IOList, "Se_FLZ_model_initialized", (bool)GlobalVar.FLZ_sVar.bModelInitialized);
                IOItems.SetValue(IOList, "Se_FLZ_sensor_connected", (bool)GlobalVar.FLZ_sVar.bSensorConnected);
                IOItems.SetValue(IOList, "Se_FLZ_sensor_fault", (bool)GlobalVar.FLZ_sVar.bSensorFault);
                IOItems.SetValue(IOList, "Se_FLZ_enabled_stream", (bool)GlobalVar.FLZ_sVar.bEnabledStream);
                IOItems.SetValue(IOList, "Se_FLZ_enabled_process", (bool)GlobalVar.FLZ_sVar.bEnabledProcess);
                IOItems.SetValue(IOList, "Se_FLZ_enabled_logging", (bool)GlobalVar.FLZ_sVar.bEnabledLogging);

                IOItems.SetValue(IOList, "Se_FRZ_model_loaded", (bool)GlobalVar.FRZ_sVar.bModelLoaded);
                IOItems.SetValue(IOList, "Se_FRZ_model_initialized", (bool)GlobalVar.FRZ_sVar.bModelInitialized);
                IOItems.SetValue(IOList, "Se_FRZ_sensor_connected", (bool)GlobalVar.FRZ_sVar.bSensorConnected);
                IOItems.SetValue(IOList, "Se_FRZ_sensor_fault", (bool)GlobalVar.FRZ_sVar.bSensorFault);
                IOItems.SetValue(IOList, "Se_FRZ_enabled_stream", (bool)GlobalVar.FRZ_sVar.bEnabledStream);
                IOItems.SetValue(IOList, "Se_FRZ_enabled_process", (bool)GlobalVar.FRZ_sVar.bEnabledProcess);
                IOItems.SetValue(IOList, "Se_FRZ_enabled_logging", (bool)GlobalVar.FRZ_sVar.bEnabledLogging);

                IOItems.SetValue(IOList, "Se_CLZ_model_loaded", (bool)GlobalVar.CLZ_sVar.bModelLoaded);
                IOItems.SetValue(IOList, "Se_CLZ_model_initialized", (bool)GlobalVar.CLZ_sVar.bModelInitialized);
                IOItems.SetValue(IOList, "Se_CLZ_sensor_connected", (bool)GlobalVar.CLZ_sVar.bSensorConnected);
                IOItems.SetValue(IOList, "Se_CLZ_sensor_fault", (bool)GlobalVar.CLZ_sVar.bSensorFault);
                IOItems.SetValue(IOList, "Se_CLZ_enabled_stream", (bool)GlobalVar.CLZ_sVar.bEnabledStream);
                IOItems.SetValue(IOList, "Se_CLZ_enabled_process", (bool)GlobalVar.CLZ_sVar.bEnabledProcess);
                IOItems.SetValue(IOList, "Se_CLZ_enabled_logging", (bool)GlobalVar.CLZ_sVar.bEnabledLogging);

                IOItems.SetValue(IOList, "Se_CRZ_model_loaded", (bool)GlobalVar.CRZ_sVar.bModelLoaded);
                IOItems.SetValue(IOList, "Se_CRZ_model_initialized", (bool)GlobalVar.CRZ_sVar.bModelInitialized);
                IOItems.SetValue(IOList, "Se_CRZ_sensor_connected", (bool)GlobalVar.CRZ_sVar.bSensorConnected);
                IOItems.SetValue(IOList, "Se_CRZ_sensor_fault", (bool)GlobalVar.CRZ_sVar.bSensorFault);
                IOItems.SetValue(IOList, "Se_CRZ_enabled_stream", (bool)GlobalVar.CRZ_sVar.bEnabledStream);
                IOItems.SetValue(IOList, "Se_CRZ_enabled_process", (bool)GlobalVar.CRZ_sVar.bEnabledProcess);
                IOItems.SetValue(IOList, "Se_CRZ_enabled_logging", (bool)GlobalVar.CRZ_sVar.bEnabledLogging);

                IOItems.SetValue(IOList, "Se_RLT_model_loaded", (bool)GlobalVar.RLT_sVar.bModelLoaded);
                IOItems.SetValue(IOList, "Se_RLT_model_initialized", (bool)GlobalVar.RLT_sVar.bModelInitialized);
                IOItems.SetValue(IOList, "Se_RLT_sensor_connected", (bool)GlobalVar.RLT_sVar.bSensorConnected);
                IOItems.SetValue(IOList, "Se_RLT_sensor_fault", (bool)GlobalVar.RLT_sVar.bSensorFault);
                IOItems.SetValue(IOList, "Se_RLT_enabled_stream", (bool)GlobalVar.RLT_sVar.bEnabledStream);
                IOItems.SetValue(IOList, "Se_RLT_enabled_process", (bool)GlobalVar.RLT_sVar.bEnabledProcess);
                IOItems.SetValue(IOList, "Se_RLT_enabled_logging", (bool)GlobalVar.RLT_sVar.bEnabledLogging);

                IOItems.SetValue(IOList, "Se_RRT_model_loaded", (bool)GlobalVar.RRT_sVar.bModelLoaded);
                IOItems.SetValue(IOList, "Se_RRT_model_initialized", (bool)GlobalVar.RRT_sVar.bModelInitialized);
                IOItems.SetValue(IOList, "Se_RRT_sensor_connected", (bool)GlobalVar.RRT_sVar.bSensorConnected);
                IOItems.SetValue(IOList, "Se_RRT_sensor_fault", (bool)GlobalVar.RRT_sVar.bSensorFault);
                IOItems.SetValue(IOList, "Se_RRT_enabled_stream", (bool)GlobalVar.RRT_sVar.bEnabledStream);
                IOItems.SetValue(IOList, "Se_RRT_enabled_process", (bool)GlobalVar.RRT_sVar.bEnabledProcess);
                IOItems.SetValue(IOList, "Se_RRT_enabled_logging", (bool)GlobalVar.RRT_sVar.bEnabledLogging);

                //20260206 Added.
                IOItems.SetValue(IOList, "Se_FLZ_YT_Detected", (bool)GlobalVar.FLZ_sVar.bDetectedCST);
                IOItems.SetValue(IOList, "Se_FRZ_YT_Detected", (bool)GlobalVar.FRZ_sVar.bDetectedCST);
                IOItems.SetValue(IOList, "Se_CZ_YT_Detected", (bool)GlobalVar.CLZ_sVar.bDetectedCST);
                IOItems.SetValue(IOList, "Se_RLT_YT_Detected", (bool)GlobalVar.RLT_sVar.bDetectedCST);
                IOItems.SetValue(IOList, "Se_RRT_YT_Detected", (bool)GlobalVar.RRT_sVar.bDetectedCST);

                if (FLZ_Client != null) IOItems.SetValue(IOList, "Se_Front_Left_Sck_Connected", (bool)FLZ_Client.Connected);
                else IOItems.SetValue(IOList, "Se_Front_Left_Sck_Connected", (bool)false);

                if (FRZ_Client != null) IOItems.SetValue(IOList, "Se_Front_Right_Sck_Connected", (bool)FRZ_Client.Connected);
                else IOItems.SetValue(IOList, "Se_Front_Right_Sck_Connected", (bool)false);

                if (CLZ_Client != null) IOItems.SetValue(IOList, "Se_Center_Sck_Connected", (bool)CLZ_Client.Connected);
                else IOItems.SetValue(IOList, "Se_Center_Sck_Connected", (bool)false);

                //TODO: Once position change, reassign CRZ to CLZ.
                //if (CRZ_Client != null) IOItems.SetValue(IOList, "Se_Center_Sck_Connected", (bool)CRZ_Client.Connected);
                //else IOItems.SetValue(IOList, "Se_Center_Sck_Connected", (bool)false);

                if (RLT_Client != null) IOItems.SetValue(IOList, "Se_Rear_Left_Sck_Connected", (bool)RLT_Client.Connected);
                else IOItems.SetValue(IOList, "Se_Rear_Left_Sck_Connected", (bool)false);

                if (RRT_Client != null) IOItems.SetValue(IOList, "Se_Rear_Right_Sck_Connected", (bool)RRT_Client.Connected);
                else IOItems.SetValue(IOList, "Se_Rear_Right_Sck_Connected", (bool)false);

                if (CPS_Client != null) IOItems.SetValue(IOList, "Se_CPS_App_Sck_Connected", ((bool)CPS_Client.Connected && !GlobalVar.HeartBeat_Fault_CPS));
                else IOItems.SetValue(IOList, "Se_CPS_App_Sck_Connected", (bool)false);

                if (ZB1_CPS_Client != null) IOItems.SetValue(IOList, "Se_CPS_ZB1_Sck_Connected", (bool)ZB1_CPS_Client.Connected);
                else IOItems.SetValue(IOList, "Se_CPS_ZB1_Sck_Connected", (bool)false);
                if (ZB2_CPS_Client != null) IOItems.SetValue(IOList, "Se_CPS_ZB2_Sck_Connected", (bool)ZB2_CPS_Client.Connected);
                else IOItems.SetValue(IOList, "Se_CPS_ZB2_Sck_Connected", (bool)false);
                if (ZB3_CPS_Client != null) IOItems.SetValue(IOList, "Se_CPS_ZB3_Sck_Connected", (bool)ZB3_CPS_Client.Connected);
                else IOItems.SetValue(IOList, "Se_CPS_ZB3_Sck_Connected", (bool)false);

                //Deprecated -- 2025.09.16
                /*
                IOItems.SetValue(IOList, "Se_FLZ_Detected_Hole", GlobalVar.FLZ_sVar.bDetected_hole);
                IOItems.SetValue(IOList, "Se_FLZ_Detected_Cone", GlobalVar.FLZ_sVar.bDetected_cone);
                IOItems.SetValue(IOList, "Se_FRZ_Detected_Hole", GlobalVar.FRZ_sVar.bDetected_hole);
                IOItems.SetValue(IOList, "Se_FRZ_Detected_Cone", GlobalVar.FRZ_sVar.bDetected_cone);
                IOItems.SetValue(IOList, "Se_CLZ_Detected_Hole", GlobalVar.CLZ_sVar.bDetected_hole);
                IOItems.SetValue(IOList, "Se_CLZ_Detected_Cone", GlobalVar.CLZ_sVar.bDetected_cone);
                IOItems.SetValue(IOList, "Se_CRZ_Detected_Hole", GlobalVar.CRZ_sVar.bDetected_hole);
                IOItems.SetValue(IOList, "Se_CRZ_Detected_Cone", GlobalVar.CRZ_sVar.bDetected_cone);

                IOItems.SetValue(IOList, "Se_RLT_Detected_Hole", GlobalVar.RLT_sVar.bDetected_hole);
                IOItems.SetValue(IOList, "Se_RLT_Detected_Cone", GlobalVar.RLT_sVar.bDetected_cone);
                IOItems.SetValue(IOList, "Se_RRT_Detected_Hole", GlobalVar.RRT_sVar.bDetected_hole);
                IOItems.SetValue(IOList, "Se_RRT_Detected_Cone", GlobalVar.RRT_sVar.bDetected_cone);
                */

                IOItems.SetValue(IOList, "Se_FLZ_Dev_Out_X_Raw", (short)GlobalVar.FLZ_sVar.devOut_x);
                IOItems.SetValue(IOList, "Se_FLZ_Dev_Out_Y_Raw", (short)GlobalVar.FLZ_sVar.devOut_y);
                IOItems.SetValue(IOList, "Se_FLZ_Dev_Out_X_mm", (short)GlobalVar.FLZ_sVar.devOut_x_mm);
                IOItems.SetValue(IOList, "Se_FLZ_Dev_Out_Y_mm", (short)GlobalVar.FLZ_sVar.devOut_y_mm);

                IOItems.SetValue(IOList, "Se_FRZ_Dev_Out_X_Raw", (short)GlobalVar.FRZ_sVar.devOut_x);
                IOItems.SetValue(IOList, "Se_FRZ_Dev_Out_Y_Raw", (short)GlobalVar.FRZ_sVar.devOut_y);
                IOItems.SetValue(IOList, "Se_FRZ_Dev_Out_X_mm", (short)GlobalVar.FRZ_sVar.devOut_x_mm);
                IOItems.SetValue(IOList, "Se_FRZ_Dev_Out_Y_mm", (short)GlobalVar.FRZ_sVar.devOut_y_mm);

                IOItems.SetValue(IOList, "Se_CLZ_Dev_Out_X_Raw", (short)GlobalVar.CLZ_sVar.devOut_x);
                IOItems.SetValue(IOList, "Se_CLZ_Dev_Out_Y_Raw", (short)GlobalVar.CLZ_sVar.devOut_y);
                IOItems.SetValue(IOList, "Se_CLZ_Dev_Out_X_mm", (short)GlobalVar.CLZ_sVar.devOut_x_mm);
                IOItems.SetValue(IOList, "Se_CLZ_Dev_Out_Y_mm", (short)GlobalVar.CLZ_sVar.devOut_y_mm);

                IOItems.SetValue(IOList, "Se_CRZ_Dev_Out_X_Raw", (short)GlobalVar.CRZ_sVar.devOut_x);
                IOItems.SetValue(IOList, "Se_CRZ_Dev_Out_Y_Raw", (short)GlobalVar.CRZ_sVar.devOut_y);
                IOItems.SetValue(IOList, "Se_CRZ_Dev_Out_X_mm", (short)GlobalVar.CRZ_sVar.devOut_x_mm);
                IOItems.SetValue(IOList, "Se_CRZ_Dev_Out_Y_mm", (short)GlobalVar.CRZ_sVar.devOut_y_mm);

                IOItems.SetValue(IOList, "Se_RLT_Dev_Out_X_Raw", (short)GlobalVar.RLT_sVar.devOut_x);
                IOItems.SetValue(IOList, "Se_RLT_Dev_Out_Y_Raw", (short)GlobalVar.RLT_sVar.devOut_y);
                IOItems.SetValue(IOList, "Se_RLT_Dev_Out_X_mm", (short)GlobalVar.RLT_sVar.devOut_x_mm);
                IOItems.SetValue(IOList, "Se_RLT_Dev_Out_Y_mm", (short)GlobalVar.RLT_sVar.devOut_y_mm);

                IOItems.SetValue(IOList, "Se_RRT_Dev_Out_X_Raw", (short)GlobalVar.RRT_sVar.devOut_x);
                IOItems.SetValue(IOList, "Se_RRT_Dev_Out_Y_Raw", (short)GlobalVar.RRT_sVar.devOut_y);
                IOItems.SetValue(IOList, "Se_RRT_Dev_Out_X_mm", (short)GlobalVar.RRT_sVar.devOut_x_mm);
                IOItems.SetValue(IOList, "Se_RRT_Dev_Out_Y_mm", (short)GlobalVar.RRT_sVar.devOut_y_mm);

                IOItems.SetValue(IOList, "Se_FLZ_Landout_Detected", (bool)GlobalVar.FLZ_sVar.bLandout_Detected);
                IOItems.SetValue(IOList, "Se_FRZ_Landout_Detected", (bool)GlobalVar.FRZ_sVar.bLandout_Detected);
                IOItems.SetValue(IOList, "Se_CLZ_Landout_Detected", (bool)GlobalVar.CLZ_sVar.bLandout_Detected);
                IOItems.SetValue(IOList, "Se_CRZ_Landout_Detected", (bool)GlobalVar.CRZ_sVar.bLandout_Detected);
                IOItems.SetValue(IOList, "Se_RLT_Landout_Detected", (bool)GlobalVar.RLT_sVar.bLandout_Detected);
                IOItems.SetValue(IOList, "Se_RRT_Landout_Detected", (bool)GlobalVar.RRT_sVar.bLandout_Detected);

                IOItems.SetValue(IOList, "Se_FLZ_LandOK_Detected", (bool)GlobalVar.FLZ_sVar.bLandOK_Detected);
                IOItems.SetValue(IOList, "Se_FRZ_LandOK_Detected", (bool)GlobalVar.FRZ_sVar.bLandOK_Detected);
                IOItems.SetValue(IOList, "Se_CZ_LandOK_Detected", (bool)GlobalVar.CLZ_sVar.bLandOK_Detected);
                //IOItems.SetValue(IOList, "Se_CRZ_CLPS_Detected", (bool)GlobalVar.CRZ_sVar.bCLPS_Detected);
                IOItems.SetValue(IOList, "Se_RLT_LandOK_Detected", (bool)GlobalVar.RLT_sVar.bLandOK_Detected);
                IOItems.SetValue(IOList, "Se_RRT_LandOK_Detected", (bool)GlobalVar.RRT_sVar.bLandOK_Detected);

                //2025.03.06 added pca results
                IOItems.SetValue(IOList, "Se_FLZ_Gantry_Dev_mm", (short)GlobalVar.FLZ_sVar.devOut_pca_z);
                IOItems.SetValue(IOList, "Se_FLZ_Height_Dev_mm", (short)GlobalVar.FLZ_sVar.devOut_pca_y);
                IOItems.SetValue(IOList, "Se_FLZ_Trolley_Dev_mm", (short)GlobalVar.FLZ_sVar.devOut_pca_x);

                IOItems.SetValue(IOList, "Se_FRZ_Gantry_Dev_mm", (short)GlobalVar.FRZ_sVar.devOut_pca_z);
                IOItems.SetValue(IOList, "Se_FRZ_Height_Dev_mm", (short)GlobalVar.FRZ_sVar.devOut_pca_y);
                IOItems.SetValue(IOList, "Se_FRZ_Trolley_Dev_mm", (short)GlobalVar.FRZ_sVar.devOut_pca_x);

                IOItems.SetValue(IOList, "Se_CLZ_Gantry_Dev_mm", (short)GlobalVar.CLZ_sVar.devOut_pca_z);
                IOItems.SetValue(IOList, "Se_CLZ_Height_Dev_mm", (short)GlobalVar.CLZ_sVar.devOut_pca_y);
                IOItems.SetValue(IOList, "Se_CLZ_Trolley_Dev_mm", (short)GlobalVar.CLZ_sVar.devOut_pca_x);

                IOItems.SetValue(IOList, "Se_CRZ_Gantry_Dev_mm", (short)GlobalVar.CRZ_sVar.devOut_pca_z);
                IOItems.SetValue(IOList, "Se_CRZ_Height_Dev_mm", (short)GlobalVar.CRZ_sVar.devOut_pca_y);
                IOItems.SetValue(IOList, "Se_CRZ_Trolley_Dev_mm", (short)GlobalVar.CRZ_sVar.devOut_pca_x);

                IOItems.SetValue(IOList, "Se_RLT_Gantry_Dev_mm", (short)GlobalVar.RLT_sVar.devOut_pca_z);
                IOItems.SetValue(IOList, "Se_RLT_Height_Dev_mm", (short)GlobalVar.RLT_sVar.devOut_pca_y);
                IOItems.SetValue(IOList, "Se_RLT_Trolley_Dev_mm", (short)GlobalVar.RLT_sVar.devOut_pca_x);

                IOItems.SetValue(IOList, "Se_RRT_Gantry_Dev_mm", (short)GlobalVar.RRT_sVar.devOut_pca_z);
                IOItems.SetValue(IOList, "Se_RRT_Height_Dev_mm", (short)GlobalVar.RRT_sVar.devOut_pca_y);
                IOItems.SetValue(IOList, "Se_RRT_Trolley_Dev_mm", (short)GlobalVar.RRT_sVar.devOut_pca_x);

                //Landout Status - PCA
                IOItems.SetValue(IOList, "Se_FLZ_Landout_Detected_PCA", (bool)GlobalVar.FLZ_sVar.bLandout_Detected_pca);
                IOItems.SetValue(IOList, "Se_FRZ_Landout_Detected_PCA", (bool)GlobalVar.FRZ_sVar.bLandout_Detected_pca);
                IOItems.SetValue(IOList, "Se_CLZ_Landout_Detected_PCA", (bool)GlobalVar.CLZ_sVar.bLandout_Detected_pca);
                IOItems.SetValue(IOList, "Se_CRZ_Landout_Detected_PCA", (bool)GlobalVar.CRZ_sVar.bLandout_Detected_pca);
                IOItems.SetValue(IOList, "Se_RLT_Landout_Detected_PCA", (bool)GlobalVar.RLT_sVar.bLandout_Detected_pca);
                IOItems.SetValue(IOList, "Se_RRT_Landout_Detected_PCA", (bool)GlobalVar.RRT_sVar.bLandout_Detected_pca);

                IOItems.SetValue(IOList, "Se_FLZ_CLPS_OK", (bool)GlobalVar.FLZ_sVar.bCLPS_OK_Detected);
                IOItems.SetValue(IOList, "Se_FRZ_CLPS_OK", (bool)GlobalVar.FRZ_sVar.bCLPS_OK_Detected);
                IOItems.SetValue(IOList, "Se_CLZ_CLPS_OK", (bool)GlobalVar.CLZ_sVar.bCLPS_OK_Detected);
                IOItems.SetValue(IOList, "Se_CRZ_CLPS_OK", (bool)GlobalVar.CRZ_sVar.bCLPS_OK_Detected);
                IOItems.SetValue(IOList, "Se_RLT_CLPS_OK", (bool)GlobalVar.RLT_sVar.bCLPS_OK_Detected);
                IOItems.SetValue(IOList, "Se_RRT_CLPS_OK", (bool)GlobalVar.RRT_sVar.bCLPS_OK_Detected);

                IOItems.SetValue(IOList, "Se_RLT_CLPS_OK_Detected_PCA_Only", (bool)GlobalVar.RLT_sVar.bCLPS_OK_Detected_pca_only);
                IOItems.SetValue(IOList, "Se_RRT_CLPS_OK_Detected_PCA_Only", (bool)GlobalVar.RRT_sVar.bCLPS_OK_Detected_pca_only);

                IOItems.SetValue(IOList, "Se_FLZ_CLPS_Detected_Out", (bool)GlobalVar.FLZ_sVar.bCLPS_Detected_Out);
                IOItems.SetValue(IOList, "Se_FRZ_CLPS_Detected_Out", (bool)GlobalVar.FRZ_sVar.bCLPS_Detected_Out);
                IOItems.SetValue(IOList, "Se_CZ_CLPS_Detected_Out", (bool)GlobalVar.CLZ_sVar.bCLPS_Detected_Out);
                IOItems.SetValue(IOList, "Se_RLT_CLPS_Detected_Out", (bool)GlobalVar.RLT_sVar.bCLPS_Detected_Out);
                IOItems.SetValue(IOList, "Se_RRT_CLPS_Detected_Out", (bool)GlobalVar.RRT_sVar.bCLPS_Detected_Out);

                IOItems.SetValue(IOList, "Se_FLZ_CLPS_OK_Detected_Out", (bool)GlobalVar.FLZ_sVar.bCLPS_OK_Detected_Out);
                IOItems.SetValue(IOList, "Se_FRZ_CLPS_OK_Detected_Out", (bool)GlobalVar.FRZ_sVar.bCLPS_OK_Detected_Out);
                IOItems.SetValue(IOList, "Se_CZ_CLPS_OK_Detected_Out", (bool)GlobalVar.CLZ_sVar.bCLPS_OK_Detected_Out);
                IOItems.SetValue(IOList, "Se_RLT_CLPS_OK_Detected_Out", (bool)GlobalVar.RLT_sVar.bCLPS_OK_Detected_Out);
                IOItems.SetValue(IOList, "Se_RRT_CLPS_OK_Detected_Out", (bool)GlobalVar.RRT_sVar.bCLPS_OK_Detected_Out);

                IOItems.SetValue(IOList, "Se_Lane1_Occupied", (bool)GlobalVar.lane_status[0].bOccupied);
                IOItems.SetValue(IOList, "Se_Lane2_Occupied", (bool)GlobalVar.lane_status[1].bOccupied);
                IOItems.SetValue(IOList, "Se_Lane3_Occupied", (bool)GlobalVar.lane_status[2].bOccupied);
                IOItems.SetValue(IOList, "Se_Lane4_Occupied", (bool)GlobalVar.lane_status[3].bOccupied);
                IOItems.SetValue(IOList, "Se_Lane5_Occupied", (bool)GlobalVar.lane_status[4].bOccupied);
                IOItems.SetValue(IOList, "Se_Lane6_Occupied", (bool)GlobalVar.lane_status[5].bOccupied);

                IOItems.SetValue(IOList, "Se_Lane1_CPS_Enabled", GlobalVar.CPS_Lane_Enable[0]);
                IOItems.SetValue(IOList, "Se_Lane2_CPS_Enabled", GlobalVar.CPS_Lane_Enable[1]);
                IOItems.SetValue(IOList, "Se_Lane3_CPS_Enabled", GlobalVar.CPS_Lane_Enable[2]);
                IOItems.SetValue(IOList, "Se_Lane4_CPS_Enabled", GlobalVar.CPS_Lane_Enable[3]);
                IOItems.SetValue(IOList, "Se_Lane5_CPS_Enabled", GlobalVar.CPS_Lane_Enable[4]);
                IOItems.SetValue(IOList, "Se_Lane6_CPS_Enabled", GlobalVar.CPS_Lane_Enable[5]);

                IOItems.SetValue(IOList, "Se_Lane1_CPS_Completed", GlobalVar.CPS_Lane_Completed[0]);
                IOItems.SetValue(IOList, "Se_Lane2_CPS_Completed", GlobalVar.CPS_Lane_Completed[1]);
                IOItems.SetValue(IOList, "Se_Lane3_CPS_Completed", GlobalVar.CPS_Lane_Completed[2]);
                IOItems.SetValue(IOList, "Se_Lane4_CPS_Completed", GlobalVar.CPS_Lane_Completed[3]);
                IOItems.SetValue(IOList, "Se_Lane5_CPS_Completed", GlobalVar.CPS_Lane_Completed[4]);
                IOItems.SetValue(IOList, "Se_Lane6_CPS_Completed", GlobalVar.CPS_Lane_Completed[5]);

                IOItems.SetValue(IOList, "Se_CPS_Lane1_RD", (short)GlobalVar.CPS_Lane_RD[0]);
                IOItems.SetValue(IOList, "Se_CPS_Lane2_RD", (short)GlobalVar.CPS_Lane_RD[1]);
                IOItems.SetValue(IOList, "Se_CPS_Lane3_RD", (short)GlobalVar.CPS_Lane_RD[2]);
                IOItems.SetValue(IOList, "Se_CPS_Lane4_RD", (short)GlobalVar.CPS_Lane_RD[3]);
                IOItems.SetValue(IOList, "Se_CPS_Lane5_RD", (short)GlobalVar.CPS_Lane_RD[4]);
                IOItems.SetValue(IOList, "Se_CPS_Lane6_RD", (short)GlobalVar.CPS_Lane_RD[5]);

                //CLODS
                if (CLODS_Client != null) IOItems.SetValue(IOList, "Se_CLODS_Sck_Connected", (bool)CLODS_Client.Connected);
                else IOItems.SetValue(IOList, "Se_CLODS_Sck_Connected", (bool)false);

                IOItems.SetValue(IOList, "Se_CLODS_Model_Loaded", (bool)GlobalVar.CLODS_sVar.bModelLoaded);
                IOItems.SetValue(IOList, "Se_CLODS_Model_Initialized", (bool)GlobalVar.CLODS_sVar.bModelInitialized);
                IOItems.SetValue(IOList, "Se_CLODS_Left_Cam_Connected", (bool)GlobalVar.CLODS_sVar.bCLODS_Left_Cam_Connected);
                IOItems.SetValue(IOList, "Se_CLODS_Right_Cam_Connected", (bool)GlobalVar.CLODS_sVar.bCLODS_Right_Cam_Connected);
                IOItems.SetValue(IOList, "Se_CLODS_Enabled", (bool)GlobalVar.CLODS_sVar.bEnabledProcess);

                IOItems.SetValue(IOList, "Se_CLODS_Detected_XT", (bool)GlobalVar.CLODS_sVar.bDetectedXT);
                IOItems.SetValue(IOList, "Se_CLODS_Detected_CST", (bool)GlobalVar.CLODS_sVar.bDetectedCST);

                IOItems.SetValue(IOList, "Se_CLODS_Landout_Detected_Left", (bool)GlobalVar.CLODS_sVar.bCLODS_Landout_Detected_Left);
                IOItems.SetValue(IOList, "Se_CLODS_Landout_Detected_Right", (bool)GlobalVar.CLODS_sVar.bCLODS_Landout_Detected_Right);
                IOItems.SetValue(IOList, "Se_CLODS_CLPS_Detected_Left", (bool)GlobalVar.CLODS_sVar.bCLODS_CLPS_Detected_Left);
                IOItems.SetValue(IOList, "Se_CLODS_CLPS_Detected_Right", (bool)GlobalVar.CLODS_sVar.bCLODS_CLPS_Detected_Right);
                IOItems.SetValue(IOList, "Se_CLODS_CLPS_OK_Detected_Left", (bool)GlobalVar.CLODS_sVar.bCLODS_CLPS_OK_Detected_Left);
                IOItems.SetValue(IOList, "Se_CLODS_CLPS_OK_Detected_Right", (bool)GlobalVar.CLODS_sVar.bCLODS_CLPS_OK_Detected_Right);

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Data Setup Error : " + ex.StackTrace + "\r\n" + ex.Message + "\r\n" + ex.Source);
            }
            var Elapsed = DateTime.Now - tStart;
            if (Elapsed.TotalMilliseconds > 100)
            {
                DebugTextBox.UpdateDebugWindow("Data Setup Delay Warning: " + Elapsed.TotalMilliseconds.ToString("F1") + " ms");
            }
        }
        public void DataParse()
        {
            var tStart = DateTime.Now;
            try
            {
                GlobalVar.Crane_Version_Info = (short)IOItems.GetValue(IOList, "Re_Crane_Version_Info");

                GlobalVar.Crane_ID = (short)IOItems.GetValue(IOList, "Re_Crane_ID");

                GlobalVar.BlockNum = (short)IOItems.GetValue(IOList, "Re_BlockNum");

                //DBW 12
                GlobalVar.TZ_offload_cycle = (bool)IOItems.GetValue(IOList, "Re_TZ_Offload_Cycle");
                GlobalVar.TZ_mount_cycle = (bool)IOItems.GetValue(IOList, "Re_TZ_mount_Cycle");

                GlobalVar.Job_Pos_B = (bool)IOItems.GetValue(IOList, "Re_Job_Pos_B");
                GlobalVar.Job_Pos_S = (bool)IOItems.GetValue(IOList, "Re_Job_Pos_S");
                GlobalVar.Job_Pos_C = (bool)IOItems.GetValue(IOList, "Re_Job_Pos_C");

                //DBW 14
                GlobalVar.SPRD_TWL_Locked = (bool)IOItems.GetValue(IOList, "Re_SPRD_TWL_Locked");
                GlobalVar.SPRD_TWL_Unlocked = (bool)IOItems.GetValue(IOList, "Re_SPRD_TWL_Unlocked");
                GlobalVar.SPRD_Landed = (bool)IOItems.GetValue(IOList, "Re_SPRD_Landed");

                GlobalVar.SPRD_20ft = (bool)IOItems.GetValue(IOList, "Re_SPRD_20ft");
                GlobalVar.SPRD_40ft = (bool)IOItems.GetValue(IOList, "Re_SPRD_40ft");
                GlobalVar.SPRD_45ft = (bool)IOItems.GetValue(IOList, "Re_SPRD_45ft");


                GlobalVar.Hoist_Stopped = (bool)IOItems.GetValue(IOList, "Re_Hoist_Stopped");
                GlobalVar.Trolley_Stopped = (bool)IOItems.GetValue(IOList, "Re_Trolley_Stopped");
                GlobalVar.Gantry_Stopped = (bool)IOItems.GetValue(IOList, "Re_Gantry_Stopped");

                GlobalVar.Above_Safe_Height = (bool)IOItems.GetValue(IOList, "Re_Above_Safe_Height");

                GlobalVar.CHS_20ft = (bool)IOItems.GetValue(IOList, "Re_Chassis_Type_20ft");
                GlobalVar.CHS_40ft = (bool)IOItems.GetValue(IOList, "Re_Chassis_Type_40ft");
                GlobalVar.CHS_45ft = (bool)IOItems.GetValue(IOList, "Re_Chassis_Type_45ft");

                GlobalVar.CHS_XT = (bool)IOItems.GetValue(IOList, "Re_EXH_Chassis");
                GlobalVar.CHS_CST = (bool)IOItems.GetValue(IOList, "Re_CST_Chassis");

                // DBW 26 ~ DBW 44
                GlobalVar.Target_Height_Pos_mm = (short)IOItems.GetValue(IOList, "Re_Target_Height_Pos_mm");
                GlobalVar.Current_Hoist_Pos_mm = (short)IOItems.GetValue(IOList, "Re_Current_Hoist_Pos_mm");

                GlobalVar.Current_Trolley_Pos_mm = (Int32)IOItems.GetValue(IOList, "Re_Current_Trolley_Pos_mm");
                GlobalVar.Target_Trolley_Pos_mm = (Int32)IOItems.GetValue(IOList, "Re_Target_Trolley_Pos_mm");

                GlobalVar.FLZ_sVar.bEnableStream = (bool)IOItems.GetValue(IOList, "Re_FLZ_Enable_Stream");
                GlobalVar.FLZ_sVar.bEnableProcess = (bool)IOItems.GetValue(IOList, "Re_FLZ_Enable_Process");
                IOItem FLZ_Enable_Process_re = IOItems.IsRisingEdge(IOList, "Re_FLZ_Enable_Process");
                if (FLZ_Enable_Process_re != null) DebugTextBox.UpdateDebugWindow("FLZ Process Enabled!");

                IOItem FLZ_Enable_Process_fe = IOItems.IsFallingEdge(IOList, "Re_FLZ_Enable_Process");
                if (FLZ_Enable_Process_fe != null)
                {
                    GlobalVar.FLZ_sVar = default;
                    GlobalVar.FLZ_sVar.location = "FRONT_LEFT";

                    DebugTextBox.UpdateDebugWindow("FLZ Process Disabled!");
                }

                GlobalVar.FLZ_sVar.bEnableLogging = (bool)IOItems.GetValue(IOList, "Re_FLZ_Enable_Logging");
                IOItem FLZ_Enable_Logging_re = IOItems.IsRisingEdge(IOList, "Re_FLZ_Enable_Logging");
                if (FLZ_Enable_Logging_re != null) DebugTextBox.UpdateDebugWindow("FLZ Logging Enabled!");
                IOItem FLZ_Enable_Logging_fe = IOItems.IsFallingEdge(IOList, "Re_FLZ_Enable_Logging");
                if (FLZ_Enable_Logging_fe != null)
                {
                    DebugTextBox.UpdateDebugWindow("FLZ Logging Disabled!");

                    if (GlobalVar.Job_Pos_B && GlobalVar.LaneNum > 0)
                    {
                        GlobalVar.lane_status[GlobalVar.LaneNum - 1].bJob_Performed = true;
                    }
                }

                GlobalVar.FRZ_sVar.bEnableStream = (bool)IOItems.GetValue(IOList, "Re_FRZ_Enable_Stream");
                GlobalVar.FRZ_sVar.bEnableProcess = (bool)IOItems.GetValue(IOList, "Re_FRZ_Enable_Process");
                IOItem FRZ_Enable_Process_re = IOItems.IsRisingEdge(IOList, "Re_FRZ_Enable_Process");
                if (FRZ_Enable_Process_re != null) DebugTextBox.UpdateDebugWindow("FRZ Process Enabled!");

                IOItem FRZ_Enable_Process_fe = IOItems.IsFallingEdge(IOList, "Re_FRZ_Enable_Process");
                if (FRZ_Enable_Process_fe != null)
                {
                    GlobalVar.FRZ_sVar = default;
                    GlobalVar.FRZ_sVar.location = "FRONT_RIGHT";

                    DebugTextBox.UpdateDebugWindow("FRZ Process Disabled!");
                }

                GlobalVar.FRZ_sVar.bEnableLogging = (bool)IOItems.GetValue(IOList, "Re_FRZ_Enable_Logging");
                IOItem FRZ_Enable_Logging_re = IOItems.IsRisingEdge(IOList, "Re_FRZ_Enable_Logging");
                if (FRZ_Enable_Logging_re != null) DebugTextBox.UpdateDebugWindow("FRZ Logging Enabled!");
                IOItem FRZ_Enable_Logging_fe = IOItems.IsFallingEdge(IOList, "Re_FRZ_Enable_Logging");
                if (FRZ_Enable_Logging_fe != null) DebugTextBox.UpdateDebugWindow("FRZ Logging Disabled!");

                GlobalVar.CLZ_sVar.bEnableStream = (bool)IOItems.GetValue(IOList, "Re_CLZ_Enable_Stream");
                GlobalVar.CLZ_sVar.bEnableProcess = (bool)IOItems.GetValue(IOList, "Re_CLZ_Enable_Process");
                IOItem CLZ_Enable_Process_re = IOItems.IsRisingEdge(IOList, "Re_CLZ_Enable_Process");
                if (CLZ_Enable_Process_re != null) DebugTextBox.UpdateDebugWindow("CLZ Process Enabled!");

                IOItem CLZ_Enable_Process_fe = IOItems.IsFallingEdge(IOList, "Re_CLZ_Enable_Process");
                if (CLZ_Enable_Process_fe != null)
                {
                    GlobalVar.CLZ_sVar = default;
                    GlobalVar.CLZ_sVar.location = "CENTER_LEFT";

                    DebugTextBox.UpdateDebugWindow("CLZ Process Disabled!");
                }

                GlobalVar.CLZ_sVar.bEnableLogging = (bool)IOItems.GetValue(IOList, "Re_CLZ_Enable_Logging");
                IOItem CLZ_Enable_Logging_re = IOItems.IsRisingEdge(IOList, "Re_CLZ_Enable_Logging");
                if (CLZ_Enable_Logging_re != null) DebugTextBox.UpdateDebugWindow("CLZ Logging Enabled!");
                IOItem CLZ_Enable_Logging_fe = IOItems.IsFallingEdge(IOList, "Re_CLZ_Enable_Logging");
                if (CLZ_Enable_Logging_fe != null) DebugTextBox.UpdateDebugWindow("CLZ Logging Disabled!");

                GlobalVar.CRZ_sVar.bEnableStream = (bool)IOItems.GetValue(IOList, "Re_CRZ_Enable_Stream");
                GlobalVar.CRZ_sVar.bEnableProcess = (bool)IOItems.GetValue(IOList, "Re_CRZ_Enable_Process");
                IOItem CRZ_Enable_Process_re = IOItems.IsRisingEdge(IOList, "Re_CRZ_Enable_Process");
                if (CRZ_Enable_Process_re != null) DebugTextBox.UpdateDebugWindow("CRZ Process Enabled!");

                IOItem CRZ_Enable_Process_fe = IOItems.IsFallingEdge(IOList, "Re_CRZ_Enable_Process");
                if (CRZ_Enable_Process_fe != null) DebugTextBox.UpdateDebugWindow("CRZ Process Disabled!");

                GlobalVar.CRZ_sVar.bEnableLogging = (bool)IOItems.GetValue(IOList, "Re_CRZ_Enable_Logging");
                IOItem CRZ_Enable_Logging_re = IOItems.IsRisingEdge(IOList, "Re_CRZ_Enable_Logging");
                if (CRZ_Enable_Logging_re != null) DebugTextBox.UpdateDebugWindow("CRZ Logging Enabled!");

                IOItem CRZ_Enable_Logging_fe = IOItems.IsFallingEdge(IOList, "Re_CRZ_Enable_Logging");
                if (CRZ_Enable_Logging_fe != null) DebugTextBox.UpdateDebugWindow("CRZ Logging Disabled!");

                GlobalVar.RLT_sVar.bEnableStream = (bool)IOItems.GetValue(IOList, "Re_RLT_Enable_Stream");
                GlobalVar.RLT_sVar.bEnableProcess = (bool)IOItems.GetValue(IOList, "Re_RLT_Enable_Process");
                IOItem RLT_Enable_Process_re = IOItems.IsRisingEdge(IOList, "Re_RLT_Enable_Process");
                if (RLT_Enable_Process_re != null)
                {
                    if (GlobalVar.RLT_Enable) GlobalVar.RLT_worker.EnsureRunning();

                    DebugTextBox.UpdateDebugWindow("RLT Process Enabled!");
                    //GlobalVar.RLT_sVar.bEnableLogging = true;

                    //if (GlobalVar.CLODS_Enable) GlobalVar.CLODS_sVar.bEnableProcess = true;

                    //if (GlobalVar.Enable_Tmini_Restart) start_tmini(true);
                }
                IOItem RLT_Enable_Process_fe = IOItems.IsFallingEdge(IOList, "Re_RLT_Enable_Process");
                if (RLT_Enable_Process_fe != null)
                {
                   
                    GlobalVar.RLT_sVar.bEnableLogging = false;

                    if (!GlobalVar.Job_Pos_B && GlobalVar.LaneNum > 0)
                    {
                        GlobalVar.lane_status[GlobalVar.LaneNum - 1].bJob_Performed = true;
                    }

                    //if (GlobalVar.CLODS_Enable)
                    //{
                    //    if (GlobalVar.RRT_sVar.bEnableProcess == false) { GlobalVar.CLODS_sVar.bEnableProcess = false; DebugTextBox.UpdateDebugWindow("CLODS Process Disabled!"); }
                    //}

                    GlobalVar.RLT_sVar = default;
                    GlobalVar.RLT_sVar.location = "REAR_LEFT";

                    DebugTextBox.UpdateDebugWindow("RLT Process Disabled!");
                }

                GlobalVar.RLT_sVar.bEnableLogging = (bool)IOItems.GetValue(IOList, "Re_RLT_Enable_Logging");
                IOItem RLT_Enable_Logging_re = IOItems.IsRisingEdge(IOList, "Re_RLT_Enable_Logging");
                if (RLT_Enable_Logging_re != null) DebugTextBox.UpdateDebugWindow("RLT Logging Enabled!");

                IOItem RLT_Enable_Logging_fe = IOItems.IsFallingEdge(IOList, "Re_RLT_Enable_Logging");
                if (RLT_Enable_Logging_fe != null) DebugTextBox.UpdateDebugWindow("RLT Logging Disabled!");

                GlobalVar.RRT_sVar.bEnableStream = (bool)IOItems.GetValue(IOList, "Re_RRT_Enable_Stream");
                GlobalVar.RRT_sVar.bEnableProcess = (bool)IOItems.GetValue(IOList, "Re_RRT_Enable_Process");
                IOItem RRT_Enable_Process_re = IOItems.IsRisingEdge(IOList, "Re_RRT_Enable_Process");
                if (RRT_Enable_Process_re != null)
                {
                    if (GlobalVar.RRT_Enable) GlobalVar.RRT_worker.EnsureRunning();

                    DebugTextBox.UpdateDebugWindow("RRT Process Enabled!");
                    //if (GlobalVar.CLODS_Enable) GlobalVar.CLODS_sVar.bEnableProcess = true;
                    //if (GlobalVar.Enable_Tmini_Restart) start_tmini(false);
                }
                IOItem RRT_Enable_Process_fe = IOItems.IsFallingEdge(IOList, "Re_RRT_Enable_Process");
                if (RRT_Enable_Process_fe != null)
                {
                    //if (GlobalVar.CLODS_Enable)
                    //{
                    //    if (GlobalVar.RLT_sVar.bEnableProcess == false) { GlobalVar.CLODS_sVar.bEnableProcess = false; DebugTextBox.UpdateDebugWindow("CLODS Process Disabled!"); }
                    //}

                    GlobalVar.RRT_sVar = default;
                    GlobalVar.RRT_sVar.location = "REAR_RIGHT";

                    DebugTextBox.UpdateDebugWindow("RRT Process Disabled!");
                }
                GlobalVar.RRT_sVar.bEnableLogging = (bool)IOItems.GetValue(IOList, "Re_RRT_Enable_Logging");
                IOItem RRT_Enable_Logging_re = IOItems.IsRisingEdge(IOList, "Re_RRT_Enable_Logging");
                if (RRT_Enable_Logging_re != null) DebugTextBox.UpdateDebugWindow("RRT Logging Enabled!");

                IOItem RRT_Enable_Logging_fe = IOItems.IsFallingEdge(IOList, "Re_RRT_Enable_Logging");
                if (RRT_Enable_Logging_fe != null) DebugTextBox.UpdateDebugWindow("RRT Logging Disabled!");

                GlobalVar.Enable_Save_Logs = (bool)IOItems.GetValue(IOList, "Re_Enable_Save_Logs");
                IOItem Re_Enable_Save_Logs = IOItems.IsRisingEdge(IOList, "Re_Enable_Save_Logs");
                if (Re_Enable_Save_Logs != null) DebugTextBox.UpdateDebugWindow("Enable Saving Logs!");

                GlobalVar.CPS_Lane_Enable_Signal[0] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane1_Enable");
                IOItem Re_CPS_Lane_Enable_Signal1 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane1_Enable");
                if (Re_CPS_Lane_Enable_Signal1 != null)
                {
                    //Force enable status if not already running.
                    if (!GlobalVar.CPS_Lane_Enable[0])
                    {
                        GlobalVar.CPS_Lane_Enable[0] = true;
                        GlobalVar.CPS_Lane_Reset[0] = false;
                        GlobalVar.lane_status[0].bCPS_Running = true;
                        GlobalVar.lane_status[0].bCPS_Performed = false;
                        DebugTextBox.UpdateDebugWindow("CPS Lane 1 Enabled! Running!");
                    }

                    DebugTextBox.UpdateDebugWindow("CPS Lane 1 Enable Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_Enable_Signal[1] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane2_Enable");
                IOItem Re_CPS_Lane_Enable_Signal2 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane2_Enable");
                if (Re_CPS_Lane_Enable_Signal2 != null)
                {
                    //Force enable status if not already running.
                    if (!GlobalVar.CPS_Lane_Enable[1])
                    {
                        GlobalVar.CPS_Lane_Enable[1] = true;
                        GlobalVar.CPS_Lane_Reset[1] = false;
                        GlobalVar.lane_status[1].bCPS_Running = true;
                        GlobalVar.lane_status[1].bCPS_Performed = false;
                        DebugTextBox.UpdateDebugWindow("CPS Lane 2 Enabled! Running!");
                    }

                    DebugTextBox.UpdateDebugWindow("CPS Lane 2 Enable Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_Enable_Signal[2] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane3_Enable");
                IOItem Re_CPS_Lane_Enable_Signal3 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane3_Enable");
                if (Re_CPS_Lane_Enable_Signal3 != null)
                {
                    //Force enable status if not already running.
                    if (!GlobalVar.CPS_Lane_Enable[2])
                    {
                        GlobalVar.CPS_Lane_Enable[2] = true;
                        GlobalVar.CPS_Lane_Reset[2] = false;
                        GlobalVar.lane_status[2].bCPS_Running = true;
                        GlobalVar.lane_status[2].bCPS_Performed = false;
                        DebugTextBox.UpdateDebugWindow("CPS Lane 3 Enabled! Running!");
                    }

                    DebugTextBox.UpdateDebugWindow("CPS Lane 3 Enable Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_Enable_Signal[3] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane4_Enable");
                IOItem Re_CPS_Lane_Enable_Signal4 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane4_Enable");
                if (Re_CPS_Lane_Enable_Signal4 != null)
                {
                    //Force enable status if not already running.
                    if (!GlobalVar.CPS_Lane_Enable[3])
                    {
                        GlobalVar.CPS_Lane_Enable[3] = true;
                        GlobalVar.CPS_Lane_Reset[3] = false;
                        GlobalVar.lane_status[3].bCPS_Running = true;
                        GlobalVar.lane_status[3].bCPS_Performed = false;
                        DebugTextBox.UpdateDebugWindow("CPS Lane 4 Enabled! Running!");
                    }

                    DebugTextBox.UpdateDebugWindow("CPS Lane 4 Enable Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_Enable_Signal[4] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane5_Enable");
                IOItem Re_CPS_Lane_Enable_Signal5 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane5_Enable");
                if (Re_CPS_Lane_Enable_Signal5 != null)
                {
                    //Force enable status if not already running.
                    if (!GlobalVar.CPS_Lane_Enable[4])
                    {
                        GlobalVar.CPS_Lane_Enable[4] = true;
                        GlobalVar.CPS_Lane_Reset[4] = false;
                        GlobalVar.lane_status[4].bCPS_Running = true;
                        GlobalVar.lane_status[4].bCPS_Performed = false;
                        DebugTextBox.UpdateDebugWindow("CPS Lane 5 Enabled! Running!");
                    }

                    DebugTextBox.UpdateDebugWindow("CPS Lane 5 Enable Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_Enable_Signal[5] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane6_Enable");
                IOItem Re_CPS_Lane_Enable_Signal6 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane6_Enable");
                if (Re_CPS_Lane_Enable_Signal6 != null)
                {
                    //Force enable status if not already running.
                    if (!GlobalVar.CPS_Lane_Enable[5])
                    {
                        GlobalVar.CPS_Lane_Enable[5] = true;
                        GlobalVar.CPS_Lane_Reset[5] = false;
                        GlobalVar.lane_status[5].bCPS_Running = true;
                        GlobalVar.lane_status[5].bCPS_Performed = false;
                        DebugTextBox.UpdateDebugWindow("CPS Lane 6 Enabled! Running!");
                    }

                    DebugTextBox.UpdateDebugWindow("CPS Lane 6 Enable Signal Rising Edge Detected");
                }


                GlobalVar.CPS_Lane_End_Signal[0] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane1_End");
                IOItem Re_CPS_Lane_End_Signal1 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane1_End");
                if (Re_CPS_Lane_End_Signal1 != null)
                {
                    //Should just disable cps.
                    DebugTextBox.UpdateDebugWindow("CPS Lane 1 End Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_End_Signal[1] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane2_End");
                IOItem Re_CPS_Lane_End_Signal2 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane2_End");
                if (Re_CPS_Lane_End_Signal2 != null)
                {
                    DebugTextBox.UpdateDebugWindow("CPS Lane 2 End Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_End_Signal[2] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane3_End");
                IOItem Re_CPS_Lane_End_Signal3 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane3_End");
                if (Re_CPS_Lane_End_Signal3 != null)
                {
                    DebugTextBox.UpdateDebugWindow("CPS Lane 3 End Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_End_Signal[3] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane4_End");
                IOItem Re_CPS_Lane_End_Signal4 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane4_End");
                if (Re_CPS_Lane_End_Signal4 != null)
                {
                    DebugTextBox.UpdateDebugWindow("CPS Lane 4 End Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_End_Signal[4] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane5_End");
                IOItem Re_CPS_Lane_End_Signal5 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane5_End");
                if (Re_CPS_Lane_End_Signal5 != null)
                {
                    DebugTextBox.UpdateDebugWindow("CPS Lane 5 End Signal Rising Edge Detected");
                }

                GlobalVar.CPS_Lane_End_Signal[5] = (bool)IOItems.GetValue(IOList, "Re_CPS_Lane6_End");
                IOItem Re_CPS_Lane_End_Signal6 = IOItems.IsRisingEdge(IOList, "Re_CPS_Lane6_End");
                if (Re_CPS_Lane_End_Signal6 != null)
                {
                    DebugTextBox.UpdateDebugWindow("CPS Lane 6 End Signal Rising Edge Detected");
                }

                var temp = (short)IOItems.GetValue(IOList, "Re_LaneNum");
                if (temp != GlobalVar.LaneNum)
                {
                    short prevLaneNumber = GlobalVar.LaneNum;
                    DebugTextBox.UpdateDebugWindow("Previous Lane Number: " + GlobalVar.LaneNum.ToString());
                    GlobalVar.LaneNum = temp;
                    DebugTextBox.UpdateDebugWindow("Active Lane Number: " + GlobalVar.LaneNum.ToString());

                    //Look-up target lane.
                    if (GlobalVar.LaneNum > 0 && GlobalVar.LaneNum < 7)
                    {
                        //2025.09.10 CPS_trigger related disconnection first.
                        if (GlobalVar.LaneNum < 3)
                        {
                            if (GlobalVar.ZB1_CPS_Enable && GlobalVar.ZB1_CPS_ip != null)
                            {
                                GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                //trigger disconnect.
                                ZB1_CPS_Disconnect();
                                //GlobalVar.ZB1_CPS_ZB_Num = 0;
                                //GlobalVar.ZB1_CPS_ip = null;
                                //GlobalVar.ZB1_CPS_sVar.Reset();
                            }
                            //Switch based on lane
                            if (GlobalVar.ZB1_CPS_Enable)
                            {
                                if (GlobalVar.LaneNum == 1)
                                {
                                    GlobalVar.ZB1_CPS_Update_to_ZB_Num = 3;
                                    //GlobalVar.ZB1_CPS_ip = GlobalVar.jetson_ip_list[2];
                                    //GlobalVar.ZB1_CPS_ZB_Num = 3;
                                    //GlobalVar.ZB1_CPS_sVar.zedboxNum = GlobalVar.ZB1_CPS_ZB_Num;
                                    //GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                    //GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;
                                }
                                else
                                {
                                    GlobalVar.ZB1_CPS_Update_to_ZB_Num = 1;
                                    //GlobalVar.ZB1_CPS_ip = GlobalVar.jetson_ip_list[0];
                                    //GlobalVar.ZB1_CPS_ZB_Num = 1;
                                    //GlobalVar.ZB1_CPS_sVar.zedboxNum = GlobalVar.ZB1_CPS_ZB_Num;
                                    //GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                    //GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = false;
                                }

                                if (ZB1_CPS_Client == null)
                                {
                                    ZB1_CPS_Init_Settings();
                                }

                                //GlobalVar.ZB1_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB1_CPS_ip), GlobalVar.ZB1_CPS_port);

                                DebugTextBox.UpdateDebugWindow("Active Job Lane: " + GlobalVar.LaneNum.ToString() + "; ZB1 CPS set to Zedbox: " + GlobalVar.ZB1_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                            }
                        }
                        else if (GlobalVar.LaneNum > 4)
                        {
                            if (GlobalVar.ZB3_CPS_Enable && GlobalVar.ZB3_CPS_ip != null)
                            {
                                GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                ZB3_CPS_Disconnect();
                                //GlobalVar.ZB3_CPS_ZB_Num = 0; GlobalVar.ZB3_CPS_ip = null;
                                //GlobalVar.ZB3_CPS_sVar.Reset();
                            }

                            if (GlobalVar.ZB3_CPS_Enable)
                            {
                                if (GlobalVar.LaneNum == 5)
                                {
                                    GlobalVar.ZB3_CPS_Update_to_ZB_Num = 7;

                                    //GlobalVar.ZB3_CPS_ip = GlobalVar.jetson_ip_list[6];
                                    //GlobalVar.ZB3_CPS_ZB_Num = 7;
                                    //GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                    //GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;
                                }
                                else
                                {
                                    GlobalVar.ZB3_CPS_Update_to_ZB_Num = 5;

                                    //GlobalVar.ZB3_CPS_ip = GlobalVar.jetson_ip_list[4];
                                    //GlobalVar.ZB3_CPS_ZB_Num = 5;
                                    //GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                    //GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = false;
                                }

                                if (ZB3_CPS_Client == null)
                                {
                                    ZB3_CPS_Init_Settings();
                                }
                                //GlobalVar.ZB3_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB3_CPS_ip), GlobalVar.ZB3_CPS_port);

                                DebugTextBox.UpdateDebugWindow("Active Job Lane: " + GlobalVar.LaneNum.ToString() + "; ZB3 CPS set to Zedbox: " + GlobalVar.ZB3_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                            }
                        }
                        else
                        {
                            if (GlobalVar.ZB2_CPS_Enable && GlobalVar.ZB2_CPS_ip != null)
                            {
                                GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                ZB2_CPS_Disconnect();
                                //GlobalVar.ZB2_CPS_ZB_Num = 0; GlobalVar.ZB2_CPS_ip = null;
                                //GlobalVar.ZB2_CPS_sVar.Reset();
                            }

                            if (GlobalVar.ZB2_CPS_Enable)
                            {
                                if (GlobalVar.LaneNum == 3)
                                {
                                    GlobalVar.ZB2_CPS_Update_to_ZB_Num = 5;
                                    //GlobalVar.ZB2_CPS_ip = GlobalVar.jetson_ip_list[4];
                                    //GlobalVar.ZB2_CPS_ZB_Num = 5;
                                    //GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                    //GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;
                                }
                                else
                                {
                                    GlobalVar.ZB2_CPS_Update_to_ZB_Num = 3;
                                    //GlobalVar.ZB2_CPS_ip = GlobalVar.jetson_ip_list[2];
                                    //GlobalVar.ZB2_CPS_ZB_Num = 3;
                                    //GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                    //GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = false;
                                }
                                //GlobalVar.ZB2_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB2_CPS_ip), GlobalVar.ZB2_CPS_port);

                                if (ZB2_CPS_Client == null)
                                {
                                    ZB2_CPS_Init_Settings();
                                }

                                DebugTextBox.UpdateDebugWindow("Active Job Lane: " + GlobalVar.LaneNum.ToString() + "; ZB2 CPS set to Zedbox: " + GlobalVar.ZB2_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                            }
                        }

                        if (prevLaneNumber > 0)
                        {
                            //DebugTextBox.UpdateDebugWindow("prevLane?: " + prevLaneNumber.ToString());
                            GlobalVar.lane_status[prevLaneNumber - 1].partial_reset();

                            //CPS-Related Reset.
                            GlobalVar.CPS_Lane_Enable[prevLaneNumber - 1] = false;
                            //GlobalVar.CPS_Lane_Completed[prevLaneNumber - 1] = false;
                            //GlobalVar.CPS_Lane_RD[prevLaneNumber - 1] = -10000;

                            //GlobalVar.Lane_Occupied[prevLaneNumber - 1] = false;

                            DebugTextBox.UpdateDebugWindow("Lane " + prevLaneNumber.ToString() + " Status Reset! -- Swap from another lane");
                        }
                        else if (prevLaneNumber == -1)
                        {
                            //at startup.
                            if (GlobalVar.LaneNum > 2)
                            {
                                GlobalVar.ZB1_CPS_Update_to_ZB_Num = 2;

                                //for init.
                                if (ZB1_CPS_Client == null)
                                {
                                    ZB1_CPS_Init_Settings();
                                }
                            }
                            if (GlobalVar.LaneNum != 3 && GlobalVar.LaneNum != 4)
                            {
                                GlobalVar.ZB2_CPS_Update_to_ZB_Num = 4;

                                //for init.
                                if (ZB2_CPS_Client == null)
                                {
                                    ZB2_CPS_Init_Settings();
                                }
                            }
                            if (GlobalVar.LaneNum < 5)
                            {
                                GlobalVar.ZB3_CPS_Update_to_ZB_Num = 6;

                                //for init.
                                if (ZB3_CPS_Client == null)
                                {
                                    ZB3_CPS_Init_Settings();
                                }
                            }
                            
                    }

                        //set new ip for left, right zedx.
                        GlobalVar.FLZ_ip = GlobalVar.jetson_ip_list[temp];
                        GlobalVar.FLZ_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.FLZ_ip), GlobalVar.FLZ_port);

                        GlobalVar.FRZ_ip = GlobalVar.jetson_ip_list[temp - 1];
                        GlobalVar.FRZ_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.FRZ_ip), GlobalVar.FRZ_port);

                        GlobalVar.CLZ_ip = GlobalVar.jetson_ip_list[temp];
                        GlobalVar.CLZ_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.CLZ_ip), GlobalVar.CLZ_port);

                        GlobalVar.CRZ_ip = GlobalVar.jetson_ip_list[temp - 1];
                        GlobalVar.CRZ_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.CRZ_ip), GlobalVar.CRZ_port);

                        //Trigger socket disconnect.
                        if (GlobalVar.FLZ_Enable) if (FLZ_Client != null) if (FLZ_Client.Connected) FLZ_Disconnect();
                        if (GlobalVar.FRZ_Enable) if (FRZ_Client != null) if (FRZ_Client.Connected) FRZ_Disconnect();
                        if (GlobalVar.CLZ_Enable) if (CLZ_Client != null) if (CLZ_Client.Connected) CLZ_Disconnect();
                        if (GlobalVar.CRZ_Enable) if (CRZ_Client != null) if (CRZ_Client.Connected) CRZ_Disconnect();
                    }
                    else
                    {
                        if (GlobalVar.LaneNum != 0) DebugTextBox.UpdateDebugWindow("Invalid Lane number received: " + GlobalVar.LaneNum.ToString());
                        else // LaneNumber = 0.
                        {
                            //Job finish,
                            //occupied lane should reset for prev active lane.
                            if (prevLaneNumber > 0 && prevLaneNumber < 7)
                            {
                                //DebugTextBox.UpdateDebugWindow("Job finish? " +  prevLaneNumber.ToString());
                                GlobalVar.lane_status[prevLaneNumber - 1].partial_reset();

                                //CPS-Related Reset.
                                GlobalVar.CPS_Lane_Enable[prevLaneNumber - 1] = false;
                                //GlobalVar.CPS_Lane_Completed[prevLaneNumber - 1] = false;
                                //GlobalVar.CPS_Lane_RD[prevLaneNumber - 1] = -10000;

                                //GlobalVar.Lane_Occupied[prevLaneNumber - 1] = false;

                                DebugTextBox.UpdateDebugWindow("Lane " + prevLaneNumber.ToString() + " Status Reset!");
                            }
                            else
                            {
                                DebugTextBox.UpdateDebugWindow("Previous Lane " + prevLaneNumber.ToString() + " Invalid Lane!");
                            }

                            DebugTextBox.UpdateDebugWindow("No active Lane: " + GlobalVar.LaneNum.ToString()); //Lane Number: 0.
                        }

                        //2025.09.22
                        //instead of switching right away, wait for sensor's data retrieval.

                        bool flz_done = true;
                        if (FLZ_Client != null) { flz_done = (FLZ_Client.Connected) ? (GlobalVar.FLZ_sVar.bRetrieve_Completed || !GlobalVar.FLZ_sVar.bLoggingTriggered) : true; }
                        bool frz_done = true;
                        if (FRZ_Client != null) { frz_done = (FRZ_Client.Connected) ? (GlobalVar.FRZ_sVar.bRetrieve_Completed || !GlobalVar.FRZ_sVar.bLoggingTriggered) : true; }
                        bool clz_done = true;
                        if (CLZ_Client != null) { clz_done = (CLZ_Client.Connected) ? (GlobalVar.CLZ_sVar.bRetrieve_Completed || !GlobalVar.CLZ_sVar.bLoggingTriggered) : true; }
                        //bool crz_done = true;
                        //if (CRZ_Client != null) { crz_done = (CRZ_Client.Connected) ? GlobalVar.CRZ_sVar.bRetrieve_Completed : true; }

                        if (flz_done && frz_done && clz_done)// && crz_done))
                        {
                            //Ready for switch.
                            GlobalVar.FLZ_ip = null; GlobalVar.FRZ_ip = null; GlobalVar.CLZ_ip = null; GlobalVar.CRZ_ip = null;

                            //Trigger socket disconnect.
                            if (FLZ_Client != null) FLZ_Disconnect();
                            if (FRZ_Client != null) FRZ_Disconnect();
                            if (CLZ_Client != null) CLZ_Disconnect();
                            //if (CRZ_Client != null) CRZ_Disconnect();

                            //Resetting ZedX - CPS apps.
                            if (GlobalVar.ZB1_CPS_Enable)
                            {
                                if (GlobalVar.ZB1_CPS_ZB_Num != 2)
                                {
                                    if (GlobalVar.ZB1_CPS_ip != null) 
                                    {
                                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                        GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                        ZB1_CPS_Disconnect();
                                        //GlobalVar.ZB1_CPS_ip = null;
                                        //GlobalVar.ZB1_CPS_sVar.Reset(); 
                                    }
                                    GlobalVar.ZB1_CPS_Update_to_ZB_Num = 2;

                                    //for init.
                                    if (ZB1_CPS_Client == null)
                                    {
                                        ZB1_CPS_Init_Settings();
                                    }

                                    //GlobalVar.ZB1_CPS_ZB_Num = 2;
                                    //GlobalVar.ZB1_CPS_sVar.zedboxNum = GlobalVar.ZB1_CPS_ZB_Num;

                                    //GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                    //GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;

                                    //GlobalVar.ZB1_CPS_ip = GlobalVar.jetson_ip_list[1];
                                    //GlobalVar.ZB1_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB1_CPS_ip), GlobalVar.ZB1_CPS_port);

                                    //Enable occupancy check signal.

                                    DebugTextBox.UpdateDebugWindow("ZB1 CPS new IP set to Zedbox: " + GlobalVar.ZB1_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                                }
                            }
                            if (GlobalVar.ZB2_CPS_Enable)
                            {
                                if (GlobalVar.ZB2_CPS_ZB_Num != 4)
                                {
                                    if (GlobalVar.ZB2_CPS_ip != null) 
                                    {
                                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                        GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                        ZB2_CPS_Disconnect(); 
                                    }
                                    //GlobalVar.ZB2_CPS_ip = null; GlobalVar.ZB2_CPS_sVar.Reset(); }
                                    GlobalVar.ZB2_CPS_Update_to_ZB_Num = 4;

                                    //for init.
                                    if (ZB2_CPS_Client == null)
                                    {
                                        ZB2_CPS_Init_Settings();
                                    }
                                    //GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                    //GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;

                                    //GlobalVar.ZB2_CPS_ip = GlobalVar.jetson_ip_list[3];
                                    //GlobalVar.ZB2_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB2_CPS_ip), GlobalVar.ZB2_CPS_port);
                                    DebugTextBox.UpdateDebugWindow("ZB2 CPS set to Zedbox: " + GlobalVar.ZB2_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                                }
                            }
                            if (GlobalVar.ZB3_CPS_Enable)
                            {
                                if (GlobalVar.ZB3_CPS_ZB_Num != 6)
                                {
                                    if (GlobalVar.ZB3_CPS_ip != null) 
                                    {
                                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                        GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                        ZB3_CPS_Disconnect(); 
                                    }// GlobalVar.ZB3_CPS_ip = null; GlobalVar.ZB3_CPS_sVar.Reset(); }
                                    GlobalVar.ZB3_CPS_Update_to_ZB_Num = 6;

                                    //for init.
                                    if (ZB3_CPS_Client == null)
                                    {
                                        ZB3_CPS_Init_Settings();
                                    }

                                    //GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                    //GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;

                                    //GlobalVar.ZB3_CPS_ip = GlobalVar.jetson_ip_list[5];
                                    //GlobalVar.ZB3_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB3_CPS_ip), GlobalVar.ZB3_CPS_port);
                                    DebugTextBox.UpdateDebugWindow("ZB3 CPS set to Zedbox: " + GlobalVar.ZB3_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                                }
                            }
                        }
                        else
                        {
                            zedbox_switch_needed = true;
                            DebugTextBox.UpdateDebugWindow("Waiting for Zedbox data retrieval before switching... FLZ: " + flz_done.ToString() + "; FRZ: " + frz_done.ToString() + "; CLZ: " + clz_done.ToString());// + "; CRZ: " + crz_done.ToString());
                        }
                    }
                }
                else if (zedbox_switch_needed)
                {
                    //Re-check retrieval status before disconnecting.
                    //2025.09.22
                    //instead of switching right away, wait for sensor's data retrieval.

                    bool flz_done = true;
                    if (FLZ_Client != null) { flz_done = (FLZ_Client.Connected) ? (GlobalVar.FLZ_sVar.bRetrieve_Completed || !GlobalVar.FLZ_sVar.bLoggingTriggered) : true; }
                    bool frz_done = true;
                    if (FRZ_Client != null) { frz_done = (FRZ_Client.Connected) ? (GlobalVar.FRZ_sVar.bRetrieve_Completed || !GlobalVar.FRZ_sVar.bLoggingTriggered) : true; }
                    bool clz_done = true;
                    if (CLZ_Client != null) { clz_done = (CLZ_Client.Connected) ? (GlobalVar.CLZ_sVar.bRetrieve_Completed || !GlobalVar.CLZ_sVar.bLoggingTriggered) : true; }

                    if (flz_done && frz_done && clz_done)
                    {
                        //Ready for switch.
                        GlobalVar.FLZ_ip = null; GlobalVar.FRZ_ip = null; GlobalVar.CLZ_ip = null; GlobalVar.CRZ_ip = null;

                        //Trigger socket disconnect.
                        if (FLZ_Client != null) FLZ_Disconnect();
                        if (FRZ_Client != null) FRZ_Disconnect();
                        if (CLZ_Client != null) CLZ_Disconnect();

                        //Resetting ZedX - CPS apps.
                        if (GlobalVar.ZB1_CPS_Enable)
                        {
                            if (GlobalVar.ZB1_CPS_ZB_Num != 2)
                            {
                                if (GlobalVar.ZB1_CPS_ip != null)
                                {
                                    GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                    GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                    ZB1_CPS_Disconnect();
                                    //GlobalVar.ZB1_CPS_ip = null;
                                    //GlobalVar.ZB1_CPS_sVar.Reset(); 
                                }

                                GlobalVar.ZB1_CPS_Update_to_ZB_Num = 2;

                                //GlobalVar.ZB1_CPS_ZB_Num = 2;
                                //GlobalVar.ZB1_CPS_sVar.zedboxNum = GlobalVar.ZB1_CPS_ZB_Num;

                                //GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                //GlobalVar.ZB1_CPS_sVar.bEnableOccupancyCheck_Right = true;

                                //GlobalVar.ZB1_CPS_ip = GlobalVar.jetson_ip_list[1];
                                //GlobalVar.ZB1_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB1_CPS_ip), GlobalVar.ZB1_CPS_port);

                                //Enable occupancy check signal.

                                DebugTextBox.UpdateDebugWindow("ZB1 CPS new IP set to Zedbox: " + GlobalVar.ZB1_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                            }
                        }
                        if (GlobalVar.ZB2_CPS_Enable)
                        {
                            if (GlobalVar.ZB2_CPS_ZB_Num != 4)
                            {
                                if (GlobalVar.ZB2_CPS_ip != null) 
                                {
                                    GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                    GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                    ZB2_CPS_Disconnect(); 
                                }
                                //GlobalVar.ZB2_CPS_ip = null; GlobalVar.ZB2_CPS_sVar.Reset(); }
                                GlobalVar.ZB2_CPS_Update_to_ZB_Num = 4;

                                //GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                //GlobalVar.ZB2_CPS_sVar.bEnableOccupancyCheck_Right = true;

                                //GlobalVar.ZB2_CPS_ip = GlobalVar.jetson_ip_list[3];
                                //GlobalVar.ZB2_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB2_CPS_ip), GlobalVar.ZB2_CPS_port);
                                DebugTextBox.UpdateDebugWindow("ZB2 CPS set to Zedbox: " + GlobalVar.ZB2_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                            }
                        }
                        if (GlobalVar.ZB3_CPS_Enable)
                        {
                            if (GlobalVar.ZB3_CPS_ZB_Num != 6)
                            {
                                if (GlobalVar.ZB3_CPS_ip != null) 
                                {
                                    GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = false;
                                    GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = false;

                                    ZB3_CPS_Disconnect(); 
                                }// GlobalVar.ZB3_CPS_ip = null; GlobalVar.ZB3_CPS_sVar.Reset(); }

                                GlobalVar.ZB3_CPS_Update_to_ZB_Num = 6;

                                //GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Left = true;
                                //GlobalVar.ZB3_CPS_sVar.bEnableOccupancyCheck_Right = true;

                                //GlobalVar.ZB3_CPS_ip = GlobalVar.jetson_ip_list[5];
                                //GlobalVar.ZB3_CPS_ipEndPoint = new IPEndPoint(IPAddress.Parse(GlobalVar.ZB3_CPS_ip), GlobalVar.ZB3_CPS_port);
                                DebugTextBox.UpdateDebugWindow("ZB3 CPS set to Zedbox: " + GlobalVar.ZB3_CPS_Update_to_ZB_Num.ToString() + " on socket reset.");
                            }
                        }

                        zedbox_switch_needed = false;
                    }
                    else
                    {
                        DebugTextBox.UpdateDebugWindow("Waiting for Zedbox data retrieval before switching... FLZ: " + flz_done.ToString() + "; FRZ: " + frz_done.ToString() + "; CLZ: " + clz_done.ToString());
                    }
                }


                GlobalVar.NewJob_Pulse = (bool)IOItems.GetValue(IOList, "Re_New_Job_pulse");
                IOItem New_Job_Pulse_re = IOItems.IsRisingEdge(IOList, "Re_New_Job_pulse");
                if (New_Job_Pulse_re != null)
                {
                    //Reset values
                    DebugTextBox.UpdateDebugWindow("New Job Pulse rising edge detected");

                    /*
                    GlobalVar.FLZ_sVar = default;
                    GlobalVar.FLZ_sVar.location = "FRONT_LEFT";
                    GlobalVar.FRZ_sVar = default;
                    GlobalVar.FRZ_sVar.location = "FRONT_RIGHT";
                    GlobalVar.CLZ_sVar = default;
                    GlobalVar.CLZ_sVar.location = "CENTER_LEFT";
                    GlobalVar.CRZ_sVar = default;
                    GlobalVar.CRZ_sVar.location = "CENTER_RIGHT";
                    GlobalVar.RLT_sVar = default;
                    GlobalVar.RLT_sVar.location = "REAR_LEFT";
                    GlobalVar.RRT_sVar = default;
                    GlobalVar.RRT_sVar.location = "REAR_RIGHT";
                    */

                    GlobalVar.lane_status[GlobalVar.LaneNum - 1].bJob_Running = true;
                    GlobalVar.lane_status[GlobalVar.LaneNum - 1].bJob_Performed = false;

                    var jobType = (GlobalVar.TZ_mount_cycle) ? "Mount" : "None";
                    if (GlobalVar.TZ_offload_cycle) jobType = "Offload";
                    var sprdSize = (GlobalVar.SPRD_40ft) ? "40" : "0";
                    if (GlobalVar.SPRD_20ft) sprdSize = "20";
                    else if (GlobalVar.SPRD_45ft) sprdSize = "45";
                    var jobPos = (GlobalVar.Job_Pos_C) ? "Center" : "None";
                    if (GlobalVar.Job_Pos_B) jobPos = "Big";
                    else if (GlobalVar.Job_Pos_S) jobPos = "Small";
                    var chassisType = (GlobalVar.CHS_XT) ? "XT" : "None";
                    if (GlobalVar.CHS_CST) chassisType = "CST";
                    var chassisSize = (GlobalVar.CHS_40ft) ? "40" : "0";
                    if (GlobalVar.CHS_20ft) chassisSize = "20";
                    else if (GlobalVar.CHS_45ft) chassisSize = "45";

                    DebugTextBox.UpdateDebugWindow("New Job - Lane: " + GlobalVar.LaneNum.ToString() + ",jobType:" + jobType + ",sprdSize:" + sprdSize + ",jobPos:" + jobPos + ",chsType:" + chassisType + ",chsSize:" + chassisSize);
                }

            }
            catch (Exception ex)
            {
                DebugTextBox.UpdateDebugWindow("Data Setup Error : " + ex.StackTrace + "\r\n" + ex.Message + "\r\n" + ex.Source);
            }
            var Elapsed = DateTime.Now - tStart;
            if (Elapsed.TotalMilliseconds > 100)
            {
                DebugTextBox.UpdateDebugWindow("Data Parse Delay Warning: " + Elapsed.TotalMilliseconds.ToString("F1") + " ms");
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (GlobalVar.RLT_Enable && GlobalVar.RLT_worker != null)
            {
                GlobalVar.RLT_worker.Dispose();
                GlobalVar.RLT_worker = null;
            }

            if (GlobalVar.RRT_Enable && GlobalVar.RRT_worker != null)
            {
                GlobalVar.RRT_worker.Dispose();
                GlobalVar.RRT_worker = null;
            }

            if (GlobalVar.CPS_Enable && GlobalVar.CPS_worker != null)
            {
                GlobalVar.CPS_worker.Dispose();
                GlobalVar.CPS_worker = null;
            }

            DebugTextBox.Shutdown();
        }

        private async void btnNginxDownload_Click(object sender, EventArgs e)
        {
            btnNginxDownload.Enabled = false; // 중복 클릭 방지

            // 비동기로 실행되므로 다운로드 중에도 UI가 멈추지 않습니다.
            bool success = await SvoUtil.DownloadSvo("FLZ", "192.168.15.245", "zedx_processor", "20251010_003635_218_CPS_ZedX_B2I3_v1.1_LANE1.svo2", @"SAVE/FLZ/B2I3/20251010_003635_218_CPS_ZedX_B2I3_v1.1_LANE1.svo2");

            if (success)
                MessageBox.Show("성공!");
            else
                MessageBox.Show("실패! 젯슨 설정이나 네트워크를 확인하세요.");

            btnNginxDownload.Enabled = true;
        }
    }
}
