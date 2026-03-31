using Emgu.CV;
using Emgu.CV.Cuda;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using Microsoft.WindowsAPICodePack.Dialogs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

namespace LTSP_Management
{
    public struct SocketVar
    {
        public string location;
        //For ZEDBOX CPS
        public int zedboxNum;

        //send
        public bool bEnableStream;
        public bool bEnableProcess;
        public bool bEnableLogging;

        public bool bLoggingTriggered;
        public bool bRetrieve_Completed;

        //zed only
        public bool bEnableOccupancyCheck_Left;
        public bool bEnableOccupancyCheck_Right;

        //recv
        public bool bConnected;
        public bool bHeartbeat_Fault;

        public int prevHeartBeat;
        public int HeartBeat_missCount;

        public bool bModelLoaded;
        public bool bModelInitialized;
        public bool bSensorConnected;
        public bool bSensorFault;

        public bool bEnabledStream;
        public bool bEnabledProcess;
        public bool bEnabledLogging;

        public int detectedCone_x;
        public int detectedCone_y;
        public int detectedCone_prob;

        public int detectedCntr_x;
        public int detectedCntr_y;
        public int detectedCntr_prob;

        public bool bDetectedXT;
        public bool bDetectedCST;
        public bool bDetectedUnknown;

        public int devOut_x;
        public int devOut_y;

        public int devOut_x_mm;
        public int devOut_y_mm;

        public bool bLandout_Detected;
        public bool bLandOK_Detected;
        public bool bCLPS_Detected;
        public bool bCLPS_OK_Detected;

        public int devOut_pca_x;
        public int devOut_pca_y;
        public int devOut_pca_z;

        public bool bLandout_Detected_pca;
        public bool bCLPS_Detected_pca;
        public bool bCLPS_OK_Detected_pca;

        public bool bRetrieve_Data_Ready;

        public bool bDetected_hole;
        public bool bDetected_cone;

        public bool bCLPS_Detected_pca_only;
        public bool bCLPS_OK_Detected_pca_only;

        //combined
        public bool bCLPS_Detected_Out;
        public bool bCLPS_OK_Detected_Out;

        //Bay_Lane Occupancy
        public bool bOccupied_Left;
        public bool bOccupied_Right;

        public bool bEmpty_Left;
        public bool bEmpty_Right;

        //2026.01.09
        public bool bValid_Occupancy_Result_Left;
        public bool bValid_Occupancy_Result_Right;

        //CLODS
        public bool bCLODS_Left_Cam_Connected;
        public bool bCLODS_Right_Cam_Connected;

        public bool bCLODS_Landout_Detected_Left;
        public bool bCLODS_Landout_Detected_Right;
        public bool bCLODS_CLPS_Detected_Left;
        public bool bCLODS_CLPS_Detected_Right;
        public bool bCLODS_CLPS_OK_Detected_Left;
        public bool bCLODS_CLPS_OK_Detected_Right;

        public void Reset()
        {
            //send
            bEnableStream = false;
            bEnableProcess = false;
            bEnableLogging = false;

            bLoggingTriggered = false;
            bRetrieve_Completed = false;

            //zed only
            bEnableOccupancyCheck_Left = false;
            bEnableOccupancyCheck_Right = false;

        //recv
            bConnected = false;
            bHeartbeat_Fault = false;

            prevHeartBeat = 0;
            HeartBeat_missCount = 0;

            bModelLoaded = false;
            bModelInitialized = false;
            bSensorConnected = false;
            bSensorFault = false;

            bEnabledStream = false;
            bEnabledProcess = false;
            bEnabledLogging = false;

            detectedCone_x = 0;
            detectedCone_y = 0;
            detectedCone_prob = 0;

            detectedCntr_x = 0;
            detectedCntr_y = 0;
            detectedCntr_prob = 0;

            bDetectedXT = false;
            bDetectedCST = false;
            bDetectedUnknown = false;

            devOut_x = 0;
            devOut_y = 0;

            devOut_x_mm = 0;
            devOut_y_mm = 0;

            bLandout_Detected = false;
            bLandOK_Detected = false;
            bCLPS_Detected = false;
            bCLPS_OK_Detected = false;

            devOut_pca_x = 0;
            devOut_pca_y = 0;
            devOut_pca_z = 0;

            bLandout_Detected_pca = false;
            bCLPS_Detected_pca = false;
            bCLPS_OK_Detected_pca = false;

            bRetrieve_Data_Ready = false;

            bDetected_hole = false;
            bDetected_cone = false;

            bCLPS_Detected_pca_only = false;
            bCLPS_OK_Detected_pca_only = false;

            //combined
            bCLPS_Detected_Out = false;
            bCLPS_OK_Detected_Out = false;

            //Bay_Lane Occupancy
            bOccupied_Left = false;
            bOccupied_Right = false;

            bEmpty_Left = false;
            bEmpty_Right = false;

            bValid_Occupancy_Result_Left = false;
            bValid_Occupancy_Result_Right = false;


            //CLODS
            bCLODS_Left_Cam_Connected = false;
            bCLODS_Right_Cam_Connected = false;

            bCLODS_Landout_Detected_Left = false;
            bCLODS_Landout_Detected_Right = false;
            bCLODS_CLPS_Detected_Left = false;
            bCLODS_CLPS_Detected_Right = false;
            bCLODS_CLPS_OK_Detected_Left = false;
            bCLODS_CLPS_OK_Detected_Right = false;
        }
    };

    public struct LaneStatus
    {
        public int LaneNumber;

        public bool bOccupied;
        public bool bEmpty;

        public bool bCPS_Running;
        public bool bCPS_Performed;

        public bool bJob_Running;
        public bool bJob_Performed;

        public void init(int laneNum)
        {
            LaneNumber = laneNum;
            bOccupied = false;
            bEmpty = true;
            bCPS_Running = false;
            bCPS_Performed = false;
            bJob_Running = false;
            bJob_Performed = false;
        }
        public void partial_reset()
        {
            //bCPS_Running = false;
            //bCPS_Performed = false;
            bJob_Running = false;
            bJob_Performed = false;
        }
        public void cps_reset()
        {
            bOccupied = false;
            bEmpty = true;
            bCPS_Running = false;
            bCPS_Performed = false;
        }
        public void reset()
        {
            bOccupied = false;
            bEmpty = true;
            bCPS_Running = false;
            bCPS_Performed = false;
            bJob_Running = false;
            bJob_Performed = false;
        }
    }

    public sealed class ChildProcessSupervisor : IDisposable
    {
        private readonly string _exePath;
        private readonly string _arguments;
        private readonly TimeSpan _healthCheckInterval;
        private readonly object _sync = new object();

        private Process _process;
        private System.Threading.Timer _healthTimer;
        private bool _disposed;
        private bool _stopping;

        public event Action<int> ProcessStarted;
        public event Action<int> ProcessRestarted;
        public event Action<int> ProcessExited;

        public ChildProcessSupervisor(string exePath)
            : this(exePath, "", TimeSpan.FromSeconds(5))
        {
        }

        public ChildProcessSupervisor(string exePath, string arguments)
            : this(exePath, arguments, TimeSpan.FromSeconds(5))
        {
        }

        public ChildProcessSupervisor(string exePath, string arguments, TimeSpan healthCheckInterval)
        {
            if (string.IsNullOrWhiteSpace(exePath))
                throw new ArgumentException("exePath is required.", "exePath");

            if (!File.Exists(exePath))
                throw new FileNotFoundException("Executable not found.", exePath);

            _exePath = exePath;
            _arguments = arguments ?? "";
            _healthCheckInterval = healthCheckInterval;
        }

        public int? CurrentPid
        {
            get
            {
                lock (_sync)
                {
                    if (_process == null)
                        return null;

                    try
                    {
                        if (_process.HasExited)
                            return null;

                        return _process.Id;
                    }
                    catch
                    {
                        return null;
                    }
                }
            }
        }

        public bool IsRunning
        {
            get
            {
                lock (_sync)
                {
                    return IsProcessAlive(_process);
                }
            }
        }

        public void Start()
        {
            ThrowIfDisposed();

            lock (_sync)
            {
                _stopping = false;

                if (IsProcessAlive(_process))
                    return;

                StartProcessLocked(false);

                if (_healthTimer == null)
                {
                    _healthTimer = new System.Threading.Timer(
                        HealthCheckCallback,
                        null,
                        _healthCheckInterval,
                        _healthCheckInterval);
                }
            }
        }

        public void EnsureRunning()
        {
            ThrowIfDisposed();

            lock (_sync)
            {
                if (_stopping)
                    return;

                if (IsProcessAlive(_process))
                    return;

                StartProcessLocked(true);
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                _stopping = true;

                if (_healthTimer != null)
                {
                    _healthTimer.Dispose();
                    _healthTimer = null;
                }

                if (_process != null)
                {
                    try
                    {
                        if (!_process.HasExited)
                        {
                            _process.Kill();
                            _process.WaitForExit(5000);
                        }
                    }
                    catch
                    {
                    }
                    finally
                    {
                        try
                        {
                            _process.Dispose();
                        }
                        catch
                        {
                        }

                        _process = null;
                    }
                }
            }
        }

        private void HealthCheckCallback(object state)
        {
            try
            {
                EnsureRunning();
            }
            catch
            {
            }
        }

        private void StartProcessLocked(bool isRestart)
        {
            CleanupDeadProcessLocked();

            Process process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = _exePath,
                Arguments = _arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(_exePath)
            };
            process.EnableRaisingEvents = true;
            process.Exited += OnProcessExited;

            bool started = process.Start();
            if (!started)
                throw new InvalidOperationException("Failed to start child process.");

            _process = process;

            if (isRestart)
            {
                if (ProcessRestarted != null)
                    ProcessRestarted(process.Id);
            }
            else
            {
                if (ProcessStarted != null)
                    ProcessStarted(process.Id);
            }
        }

        private void OnProcessExited(object sender, EventArgs e)
        {
            Process exitedProcess = sender as Process;
            int pid = -1;

            if (exitedProcess != null)
            {
                try
                {
                    pid = exitedProcess.Id;
                }
                catch
                {
                }
            }

            if (ProcessExited != null)
                ProcessExited(pid);

            lock (_sync)
            {
                if (_stopping || _disposed)
                    return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    EnsureRunning();
                }
                catch
                {
                }
            });
        }

        private void CleanupDeadProcessLocked()
        {
            if (_process == null)
                return;

            if (IsProcessAlive(_process))
                return;

            try
            {
                _process.Dispose();
            }
            catch
            {
            }

            _process = null;
        }

        private static bool IsProcessAlive(Process process)
        {
            if (process == null)
                return false;

            try
            {
                return !process.HasExited;
            }
            catch
            {
                return false;
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException("ChildProcessSupervisor");
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed)
                    return;

                _disposed = true;
            }

            Stop();
        }
    }

    class GlobalVar
    {
        #region PLC
        public static IPEndPoint m_IPEndPoint;
        public static string PLC_IP;
        public static int Receive_Length = 60;
        public static int Send_Length = 42;
        public static short Dest_Port;
        public static int nInterval_Send = 500;

        public static DateTime PLCData_Send = DateTime.Now;
        #endregion

        public static DateTime Reconnection_Delay = DateTime.Now;

        public static string[] jetson_ip_list = new string[7];
        public static LaneStatus[] lane_status = new LaneStatus[6];

        public static bool[] Job_Lane_Running = new bool[6];
        public static bool[] Job_Lane_Completed = new bool[6];

        //2025.02.16 Updating Interface App Variables
        #region Front-Left ZedX
        public static string FLZ_ip;
        public static IPEndPoint FLZ_ipEndPoint;
        public const int FLZ_port = 8888;
        public const int FLZ_SENDLEN = 200;
        public const int FLZ_RECVLEN = 200;

        public static SocketVar FLZ_sVar = default;    
        public static string FLZ_save_path;
        public static string FLZ_last_save_filename;
        public static string FLZ_last_retrieved_filename;

        public static bool FLZ_Enable = false;

        public static string FLZ_LastCommand = "INIT";
        public static bool FLZ_Data_Received = false;
        public static bool FLZ_Data_Sent = false;

        public static DateTime FLZ_Data_Send_Time = DateTime.Now;
        #endregion

        #region Front-Right ZedX
        public static string FRZ_ip;
        public static IPEndPoint FRZ_ipEndPoint;
        public const int FRZ_port = 8888;
        public const int FRZ_SENDLEN = 200;
        public const int FRZ_RECVLEN = 200;

        public static SocketVar FRZ_sVar = default;
        public static string FRZ_save_path;
        public static string FRZ_last_save_filename;
        public static string FRZ_last_retrieved_filename;

        public static bool FRZ_Enable = false;

        public static string FRZ_LastCommand = "INIT";
        public static bool FRZ_Data_Received = false;
        public static bool FRZ_Data_Sent = false;

        public static DateTime FRZ_Data_Send_Time = DateTime.Now;
        #endregion

        #region Center-Left ZedX
        public static string CLZ_ip;
        public static IPEndPoint CLZ_ipEndPoint;
        public const int CLZ_port = 9999;
        public const int CLZ_SENDLEN = 200;
        public const int CLZ_RECVLEN = 200;

        public static SocketVar CLZ_sVar = default;
        public static string CLZ_save_path;
        public static string CLZ_last_save_filename;
        public static string CLZ_last_retrieved_filename;

        public static bool CLZ_Enable = false;

        public static string CLZ_LastCommand = "INIT";
        public static bool CLZ_Data_Received = false;
        public static bool CLZ_Data_Sent = false;

        public static DateTime CLZ_Data_Send_Time = DateTime.Now;
        #endregion

        #region Center-Right ZedX
        public static string CRZ_ip;
        public static IPEndPoint CRZ_ipEndPoint;
        public const int CRZ_port = 9999;
        public const int CRZ_SENDLEN = 200;
        public const int CRZ_RECVLEN = 200;

        public static SocketVar CRZ_sVar = default;
        public static string CRZ_save_path;
        public static string CRZ_last_save_filename;
        public static string CRZ_last_retrieved_filename;

        public static bool CRZ_Enable = false;

        public static string CRZ_LastCommand = "INIT";
        public static bool CRZ_Data_Received = false;
        public static bool CRZ_Data_Sent = false;

        public static DateTime CRZ_Data_Send_Time = DateTime.Now;
        #endregion

        #region ZedBox_CPS_Sck_1
        public static string ZB1_CPS_ip;
        public static IPEndPoint ZB1_CPS_ipEndPoint;
        public const int ZB1_CPS_port = 8888;
        public const int ZB1_CPS_SENDLEN = 200;
        public const int ZB1_CPS_RECVLEN = 200;

        public static SocketVar ZB1_CPS_sVar = default;
        public static string ZB1_CPS_save_path;
        public static string ZB1_CPS_last_save_filename;
        public static string ZB1_CPS_last_retrieved_filename;

        public static bool ZB1_CPS_Enable = false;
        public static int ZB1_CPS_ZB_Num = 0;
        public static bool ZB1_CPS_Disconnect_Signal = false;

        //Temporary storage.
        public static int ZB1_CPS_Update_to_ZB_Num = 0;


        public static string ZB1_CPS_LastCommand = "INIT";
        public static bool ZB1_CPS_Data_Received = false;
        public static bool ZB1_CPS_Data_Sent = false;

        public static DateTime ZB1_CPS_Data_Send_Time = DateTime.Now;
        #endregion

        #region ZedBox_CPS_Sck_2
        public static string ZB2_CPS_ip;
        public static IPEndPoint ZB2_CPS_ipEndPoint;
        public const int ZB2_CPS_port = 8888;
        public const int ZB2_CPS_SENDLEN = 200;
        public const int ZB2_CPS_RECVLEN = 200;

        public static SocketVar ZB2_CPS_sVar = default;
        public static string ZB2_CPS_save_path;
        public static string ZB2_CPS_last_save_filename;
        public static string ZB2_CPS_last_retrieved_filename;

        public static bool ZB2_CPS_Enable = false;
        public static int ZB2_CPS_ZB_Num = 0;
        public static bool ZB2_CPS_Disconnect_Signal = false;

        //Temporary storage.
        public static int ZB2_CPS_Update_to_ZB_Num = 0;


        public static string ZB2_CPS_LastCommand = "INIT";
        public static bool ZB2_CPS_Data_Received = false;
        public static bool ZB2_CPS_Data_Sent = false;

        public static DateTime ZB2_CPS_Data_Send_Time = DateTime.Now;
        #endregion

        #region ZedBox_CPS_Sck_3
        public static string ZB3_CPS_ip;
        public static IPEndPoint ZB3_CPS_ipEndPoint;
        public const int ZB3_CPS_port = 8888;
        public const int ZB3_CPS_SENDLEN = 200;
        public const int ZB3_CPS_RECVLEN = 200;

        public static SocketVar ZB3_CPS_sVar = default;
        public static string ZB3_CPS_save_path;
        public static string ZB3_CPS_last_save_filename;
        public static string ZB3_CPS_last_retrieved_filename;

        public static bool ZB3_CPS_Enable = false;
        public static int ZB3_CPS_ZB_Num = 0;
        public static bool ZB3_CPS_Disconnect_Signal = false;

        //Temporary storage.
        public static int ZB3_CPS_Update_to_ZB_Num = 0;


        public static string ZB3_CPS_LastCommand = "INIT";
        public static bool ZB3_CPS_Data_Received = false;
        public static bool ZB3_CPS_Data_Sent = false;

        public static DateTime ZB3_CPS_Data_Send_Time = DateTime.Now;
        #endregion

        #region Rear-Left Tmini
        public const string RLT_ip = "127.0.0.1";
        public static IPEndPoint RLT_ipEndPoint;
        public static int RLT_port = 8888;
        public const int RLT_SENDLEN = 50;
        public const int RLT_RECVLEN = 50;

        public static SocketVar RLT_sVar = default;

        public static bool RLT_Enable = false;

        public static string RLT_LastCommand = "INIT";
        public static bool RLT_Data_Received = false;
        public static bool RLT_Data_Sent = false;

        public static DateTime RLT_Data_Send_Time = DateTime.Now;

        public static ChildProcessSupervisor RLT_worker;

        #endregion
        #region Rear-Right Tmini
        public const string RRT_ip = "127.0.0.1";
        public static IPEndPoint RRT_ipEndPoint;
        public static int RRT_port = 9999;
        public const int RRT_SENDLEN = 50;
        public const int RRT_RECVLEN = 50;

        public static SocketVar RRT_sVar = default;

        public static bool RRT_Enable = false;

        public static string RRT_LastCommand = "INIT";
        public static bool RRT_Data_Received = false;
        public static bool RRT_Data_Sent = false;

        public static DateTime RRT_Data_Send_Time = DateTime.Now;

        public static ChildProcessSupervisor RRT_worker;

        #endregion

        //2026.03.19 Thread 중복실행 방지.
        public static bool FLZ_Retrieve_thread_on = false;
        public static bool FRZ_Retrieve_thread_on = false;
        public static bool CLZ_Retrieve_thread_on = false;
        public static bool CRZ_Retrieve_thread_on = false;
        public static bool ZB1_CPS_Retrieve_thread_on = false;
        public static bool ZB2_CPS_Retrieve_thread_on = false;
        public static bool ZB3_CPS_Retrieve_thread_on = false;
        
        //2025.08.21 Adding CPS interface variables.
        #region CPS T-Mini

        public static bool CPS_Enable = false;
        public const string CPS_ip = "127.0.0.1";
        public static IPEndPoint CPS_ipEndPoint;
        public static int CPS_port = 8001;
        public const int CPS_SENDLEN = 50;
        public const int CPS_RECVLEN = 50;
        public static string CPS_LastCommand = "INIT";
        public static bool CPS_Data_Received = false;
        public static bool CPS_Data_Sent = false;
        public static DateTime CPS_Data_Send_Time = DateTime.Now;

        public static ChildProcessSupervisor CPS_worker;

        //not in use.
        public static SocketVar CPS_sVar = default;

        public static int prevHeartBeat_CPS = 0;
        public static int currentHeartBeat_CPS = 0;
        public static bool HeartBeat_Fault_CPS = false;
        public static int heartbeat_fault_counter_CPS = 0;

        //SEND
        public static bool[] CPS_Lane_Enable = new bool[6];
        public static bool[] CPS_Lane_Reset = new bool[6];
        
        //RECV from PLC.
        public static bool[] CPS_Lane_End_Signal = new bool[6];
        public static bool[] CPS_Lane_Enable_Signal = new bool[6];

        //RECV
        public static bool[] CPS_Lane_Enabled = new bool[6];
        public static int[] CPS_Lane_Fault = new int[6];
        public static int[] CPS_Lane_DfromSensor = new int[6];
        public static int[] CPS_Lane_RD = new int[6];

        //Resets after completion of active job.
        public static bool[] CPS_Lane_Completed = new bool[6];

        #endregion

        #region CLODS

        public static bool CLODS_Enable = false;
        public const string CLODS_ip = "127.0.0.1";
        public static IPEndPoint CLODS_ipEndPoint;
        public static int CLODS_port = 8002;
        public const int CLODS_SENDLEN = 50;
        public const int CLODS_RECVLEN = 50;
        public static string CLODS_LastCommand = "INIT";
        public static bool CLODS_Data_Received = false;
        public static bool CLODS_Data_Sent = false;
        public static DateTime CLODS_Data_Send_Time = DateTime.Now;

        public static SocketVar CLODS_sVar = default;


        #endregion

        public static double zedx_near_x_mm_per_pixel = 3.0;
        public static double zedx_near_y_mm_per_pixel = 3.0;
        public static double zedx_far_x_mm_per_pixel = 5.0;
        public static double zedx_far_y_mm_per_pixel = 5.0;

        public static double tmini_near_x_mm_per_pixel = 3.0;
        public static double tmini_near_y_mm_per_pixel = 3.0;
        public static double tmini_far_x_mm_per_pixel = 5.0;
        public static double tmini_far_y_mm_per_pixel = 5.0;

        //PLC Comm Bits
        //RECV
        public static short Crane_Version_Info;
        public static short Crane_ID;

        public static short BlockNum = -1;
        public static short LaneNum = -1;

        public static bool NewJob_Pulse = false;

        public static bool TZ_offload_cycle = false;
        public static bool TZ_mount_cycle = false;

        public static bool Job_Pos_B = false;
        public static bool Job_Pos_S = false;
        public static bool Job_Pos_C = false;

        public static bool SPRD_TWL_Locked = false;
        public static bool SPRD_TWL_Unlocked = false;
        public static bool SPRD_Landed = false;

        public static bool SPRD_20ft = false;
        public static bool SPRD_40ft = false;
        public static bool SPRD_45ft = false;

        public static bool CHS_20ft = false;
        public static bool CHS_40ft = false;
        public static bool CHS_45ft = false;

        public static bool CHS_XT = false;
        public static bool CHS_CST = false;

        public static bool Hoist_Stopped = false;
        public static bool Trolley_Stopped = false;
        public static bool Gantry_Stopped = false;

        public static bool Above_Safe_Height = false;

        public static short Target_Height_Pos_mm = 0;
        public static short Current_Hoist_Pos_mm = 0;
        public static int Current_Trolley_Pos_mm = 0;
        public static int Target_Trolley_Pos_mm = 0;

        public static bool Enable_Save_Logs = false;
        public static bool ENABLE_SAVE_LOG_BIT = false;

        public static string TMINI_LEFT_PATH;
        public static string TMINI_RIGHT_PATH;
        public static string TMINI_CPS_PATH;

        public static bool Enable_Tmini_Restart = false;

        public static bool[] Lane_Occupied = new bool[6];

        //Timer for delay check
        public static DateTime PLC_Last_Sent = DateTime.Now;
        public static DateTime PLC_Last_Received = DateTime.Now;

    }
}
