using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
#if CONFIG_LIBRARY
using ACOCDBMSInterface;
#endif
using System.Data.SqlClient;
using System.Collections;
using System.Windows.Forms;
using System.Reflection;
using System.Diagnostics;
using DebugWindowTextLogger;
using System.Collections.Concurrent;

namespace LTSP_Management
{
    public class Common
    {
        public enum SocketType
        {
            ACOCSocket = 1,
            ABMSSocket = 2,
            CSLSocket = 3
        }
        static public string GetProgramVersion()
        {
            //Program Name & Version
            //Version Info
            Assembly assemObj = Assembly.GetExecutingAssembly();
            //Version v = assemObj.GetName().Version;
            string[] assemInfo = assemObj.FullName.Split(Convert.ToChar(","));
            string[] verInfo = assemInfo[1].Split(Convert.ToChar("="));
            return verInfo[1];
        }
        static public string GetProgramName()
        {
            //Program Name & Version
            //Version Info
            Assembly assemObj = Assembly.GetExecutingAssembly();
            //Version v = assemObj.GetName().Version;
            string[] assemInfo = assemObj.FullName.Split(Convert.ToChar(","));
            return assemInfo[0];
        }

        static public DateTime TimeStringToDateTime(string DateTimeString)
        {

            try
            {
                string ParsedString;

                ParsedString = DateTimeString.Substring(0, 4) + "-"
                    + DateTimeString.Substring(4, 2) + "-"
                    + DateTimeString.Substring(6, 2) + " "
                    + DateTimeString.Substring(8, 2) + ":"
                    + DateTimeString.Substring(10, 2) + ":"
                    + DateTimeString.Substring(12, 2) + "."
                    + DateTimeString.Substring(14, 3);

                return DateTime.Parse(ParsedString);
            }
            catch (Exception ex)
            {
                //DbgAMMErr.UpdateDebugWindow(DbgCUIErrErrorFormat.GetLogFormat(null, ex, "", ACOCCommon.LogFormat.ErrorTypes.Et4_System_error));
                return DateTime.Parse("0000-00-00 00:00:00.000");
                throw ex;
            }
        }

        [DllImport("kernel32.dll")]
        static public extern bool SetLocalTime(ref SYSTEMTIME lpLocalTime);

        public struct SYSTEMTIME
        {
            public short Year, Month, DayOfWeek, Day, Hour, Minute, Second, Millisecond;
        }

        static public string EncryptPassword(string password)
        {
            System.Security.Cryptography.SHA1 SHA1 = default(System.Security.Cryptography.SHA1);
            System.Text.Encoding Encoding = default(System.Text.Encoding);
            byte[] Bytes = null;
            byte[] HashBytes = null;
            string EncryptedPassword = null;

            try
            {
                Encoding = System.Text.Encoding.UTF8;
                SHA1 = new System.Security.Cryptography.SHA1CryptoServiceProvider();

                Bytes = Encoding.GetBytes(password);
                HashBytes = SHA1.ComputeHash(Bytes);
                EncryptedPassword = Convert.ToBase64String(HashBytes);

                return EncryptedPassword;
            }
            catch (Exception ex)
            {
                ////Exception handling if used.
                ////Update debug window and error log file
                //DebugTextBoxControl.UpdateDebugWindow("EXCPTIOIN:" + ex.StackTrace + ":" + ex.Message + ":" + ex.Source);
                return "";
                throw ex;


            }


        }

        static public short Bytes2Short(byte highByte, byte lowByte)
        {
            byte[] Bytes = new byte[] { lowByte, highByte };
            return BitConverter.ToInt16(Bytes, 0);
        }

        static public void Short2Bytes(short value, ref byte highByte, ref byte lowByte)
        {
            highByte = (byte)(value >> 8);
            lowByte = (byte)value;
        }

        static public void SetupDebugText(DebugText target,
                                        string processName,
                                        TextBox targetTextBox,
                                        bool displayEnabled = true)
        {
            if (target != null)
            {
                target.DebugTextBox = targetTextBox;
                ////Displayed data will be automatically saved by debuglogger   
                target.AddLog = true;
                ////Debugtext box control enabled   
                target.Enabled = true;
                ////user can turn off the display on the textbox for better performance but logging function can be performed by addlog option   
                target.DisplayEnabled = displayEnabled;
                ////Initialize Debug text logger   
                if (target.DebugLogger == null)
                    target.DebugLogger = new DebugWindowTextLogger.TextLogger();
                ////Set log file directory if it does not exist, automatically generated.   
                target.DebugLogger.LogFilePath = AppDomain.CurrentDomain.BaseDirectory + "\\Log";
                ////Set the File name header    
                target.DebugLogger.FileNameHeader = GetProgramName() + "." + GetProgramVersion() + "_" + processName + ".Log.";
            }

        }

        //ini file handling class
        public class IniUtil
        {

            private string iniPath;

            public IniUtil(string path)
            {
                this.iniPath = path;  //INI File source
            }

            [DllImport("kernel32.dll")]
            private static extern int GetPrivateProfileString(    // GetIniValue
                String section,
                String key,
                String def,
                StringBuilder retVal,
                int size,
                String filePath);



            [DllImport("kernel32.dll")]
            private static extern long WritePrivateProfileString(  // SetIniValue
                String section,
                String key,
                String val,
                String filePath);


            // Read INI value
            public String GetIniValue(String Section, String Key, string Default = "")
            {
                StringBuilder temp = new StringBuilder(32767);
                int i = GetPrivateProfileString(Section, Key, Default, temp, 32767, iniPath);
                return temp.ToString();
            }

            // Write INI value
            public void SetIniValue(String Section, String Key, String Value)
            {
                WritePrivateProfileString(Section, Key, Value, iniPath);
            }
        }

        public class QueueWrapper
        {

            private System.Collections.Queue thisQueue = new System.Collections.Queue();
            public DebugWindowTextLogger.DebugText DebugTextBox;

            public QueueWrapper()
            {
            }

            public QueueWrapper(DebugWindowTextLogger.DebugText DebugTextObject)
            {
                DebugTextBox = DebugTextObject;
            }

            public int Count
            {
                get
                {
                    try
                    {
                        Monitor.Enter(this);
                        int count = thisQueue.Count;
                        return count;
                    }
                    catch (Exception ex)
                    {
                        DebugTextBox.UpdateDebugWindow("Err Queue:" + ex.Message + ":" + ex.StackTrace + ":" + ex.Source.ToString());
                        return -1;
                    }
                    finally
                    {
                        Monitor.Exit(this);
                    }


                }
            }

            public object Dequeue()
            {
                try
                {
                    Monitor.Enter(this);
                    return thisQueue.Dequeue();
                }
                catch (Exception ex)
                {
                    DebugTextBox.UpdateDebugWindow("Err Queue:" + ex.Message + ":" + ex.StackTrace + ":" + ex.Source.ToString());
                    return null;
                }
                finally
                {
                    Monitor.Exit(this);
                }
            }

            public void Enqueue(object obj)
            {
                try
                {
                    Monitor.Enter(this);
                    thisQueue.Enqueue(obj);
                }
                catch (Exception ex)
                {
                    DebugTextBox.UpdateDebugWindow("Err Queue:" + ex.Message + ":" + ex.StackTrace + ":" + ex.Source.ToString());
                }
                finally
                {
                    Monitor.Exit(this);
                }

            }

            public void Clear()
            {
                try
                {
                    Monitor.Enter(this);
                    thisQueue.Clear();
                }
                catch (Exception ex)
                {
                    DebugTextBox.UpdateDebugWindow("Err Queue:" + ex.Message + ":" + ex.StackTrace + ":" + ex.Source.ToString());
                }
                finally
                {
                    Monitor.Exit(this);
                }

            }

            public object Peek()
            {
                try
                {
                    Monitor.Enter(this);
                    return thisQueue.Peek();
                }
                catch (Exception ex)
                {
                    DebugTextBox.UpdateDebugWindow("Err Queue:" + ex.Message + ":" + ex.StackTrace + ":" + ex.Source.ToString());
                    return null;
                }
                finally
                {
                    Monitor.Exit(this);
                }

            }

            public object Clone()
            {
                try
                {
                    Monitor.Enter(this);
                    return thisQueue.Clone();
                }
                catch (Exception ex)
                {
                    DebugTextBox.UpdateDebugWindow("Err Queue:" + ex.Message + ":" + ex.StackTrace + ":" + ex.Source.ToString());
                    return null;
                }
                finally
                {
                    Monitor.Exit(this);
                }

            }

            public bool Contains(object obj)
            {
                try
                {
                    Monitor.Enter(this);
                    return thisQueue.Contains(obj);
                }
                catch (Exception ex)
                {
                    DebugTextBox.UpdateDebugWindow("Err Queue:" + ex.Message + ":" + ex.StackTrace + ":" + ex.Source.ToString());
                    return false;
                }
                finally
                {
                    Monitor.Exit(this);
                }
            }


        }
        public class PerformChecker
        {
            private const double MAX_VAL = 100000000000.0d;
            private const double MIN_VAL = -10000000000.0d;
            private const string _SEP = ";";
            public string Tag = "";
            public double TimeoutSec = 2.0;
            private DateTime m_startTime = DateTime.Now;
            private double m_Average = 0.0d, m_totalSum = 0.0d, m_totalCount = 0.0d, m_stdDev = 0.0d, m_actualval = 0.0d;
            private double m_Max = MIN_VAL, m_min = MAX_VAL;
            private double m_totalSTDSum = 0.0d;


            public void Reset()
            {
                m_actualval = 0.0d;
                m_Average = 0.0d;
                m_totalSum = 0.0d;
                m_totalCount = 0.0d;
                m_stdDev = 0.0d;
                m_totalSTDSum = 0.0d;
                m_Max = MIN_VAL;
                m_min = MAX_VAL;
            }

            public double ProcTSec
            {
                get
                {
                    return m_actualval;
                }
            }

            public double CurrentTsec
            {
                get
                {
                    TimeSpan tSpan = DateTime.Now - m_startTime;
                    return Math.Abs(tSpan.TotalSeconds);

                }
            }
            public double AverageSec
            {
                get { return m_Average; }
            }

            public double StdDevSec
            {
                get { return m_stdDev; }
            }

            public int TotalSamples
            {
                get { return Convert.ToInt32(m_totalCount); }
            }
            public double TotalTimeSec
            {
                get { return m_totalSum; }
            }

            public double MaxTimeSec
            {
                get { return m_Max; }
            }

            public double MinTimeSec
            {
                get { return m_min; }
            }

            public void StartTimer()
            {
                m_startTime = DateTime.Now;
            }

            public void StopTimer()
            {
                TimeSpan tSpan = DateTime.Now - m_startTime;
                m_actualval = Math.Abs(tSpan.TotalSeconds);
                if (m_actualval > m_Max) m_Max = m_actualval;
                if (m_actualval < m_min) m_min = m_actualval;
                m_totalCount++;
                m_totalSum += m_actualval;
                m_Average = m_totalSum / m_totalCount;
                m_totalSTDSum += Math.Pow((m_actualval - m_Average), 2.0d);
                m_stdDev = m_totalSTDSum / m_totalCount;
            }

            public void SetTime(double sec)
            {
                m_actualval = sec;
                if (m_actualval > m_Max) m_Max = m_actualval;
                if (m_actualval < m_min) m_min = m_actualval;
                m_totalCount++;
                m_totalSum += m_actualval;
                m_Average = m_totalSum / m_totalCount;
                m_totalSTDSum += Math.Pow((m_actualval - m_Average), 2.0d);
                m_stdDev = m_totalSTDSum / m_totalCount;

            }
            public string DispOutput(string debug)
            {
                string result = debug + ";";
                try
                {
                    if (MaxTimeSec != MIN_VAL)
                    {
                        result += "t/a/mx/mi/sd/c/tt=" + ProcTSec.ToString("0.000") + _SEP + AverageSec.ToString("0.000") +
                          _SEP + MaxTimeSec.ToString("0.000") + _SEP + MinTimeSec.ToString("0.000") + _SEP + StdDevSec.ToString("0.000") +
                          _SEP + TotalSamples.ToString("0") + _SEP + TotalTimeSec.ToString("0.0");
                    }
                }
                catch (Exception ex)
                {
                    Form1.DebugTextBox.UpdateDebugWindow(ex.Message + ";" + ex.StackTrace);
                }
                result += ";" + Tag;
                return result;
            }
        }

        /// <summary>
        /// [최종 비동기 래퍼]
        /// '진짜' DebugText 인스턴스를 매개변수로 받아 감쌉니다.
        /// 3-param 시그니처를 동일하게 제공하며, 내부 스레드 예외 발생 시
        /// '진짜' 인스턴스를 통해 로그를 기록합니다.
        /// </summary>
        public class AsyncLoggerWrapper
        {
            // 1. 큐 (3개의 매개변수를 모두 저장)
            private struct LogItem
            {
                public string DebugString;
                public DebugText.LogLevel LogLevel;
                public bool DisplayDateFlag;
            }

            private readonly BlockingCollection<LogItem> _logQueue = new BlockingCollection<LogItem>();
            private readonly Thread _loggingThread;

            // 2. '진짜' DebugText 인스턴스를 저장할 변수
            private readonly DebugText _realDebugText;

            /// <summary>
            /// 비동기 래퍼를 생성합니다.
            /// </summary>
            /// <param name="realDebugTextInstance">실제 UI 작업을 수행할 '진짜' DebugText 객체</param>
            public AsyncLoggerWrapper(DebugText realDebugTextInstance, string name)
            {
                // _realDebugText가 null이면 치명적이므로 먼저 확인합니다.
                if (realDebugTextInstance == null)
                {
                    throw new ArgumentNullException(nameof(realDebugTextInstance),
                        "AsyncLoggerWrapper는 null이 아닌 DebugText 인스턴스가 필요합니다.");
                }

                try
                {
                    _realDebugText = realDebugTextInstance;

                    // 소비자 스레드 시작
                    _loggingThread = new Thread(LogProcessor)
                    {
                        IsBackground = true,
                        // 1. 스레드 이름 설정 (요청하신 대로 로그에 사용)
                        Name = name
                    };
                    _loggingThread.Start();

                    // 2. [수정된 TRACE 로그]
                    //    _realDebugText 객체의 타입과 해시코드를 이용해 고유성을 표시합니다.
                    string realObjectInfo = $"{_realDebugText.GetType().Name}@{_realDebugText.GetHashCode():X}";

                    this.UpdateDebugWindow(
                        $"[TRACE][AsyncLogger] Thread '{_loggingThread.Name}' started. Attached to: {realObjectInfo}",
                        DebugText.LogLevel.L5_debug, // TRACE 레벨이 있다면 L5_debug 또는 그 이상으로 설정
                        true);
                }
                catch (Exception ex)
                {
                    // 스레드 시작 실패 시, '진짜' 로거로 직접 기록 시도
                    try
                    {
                        // _realDebugText가 null일 수도 있으므로 (가능성은 낮지만) 확인
                        _realDebugText?.UpdateDebugWindow(
                            "[FATAL][AsyncLogger] 생성 실패! 스레드 시작 오류: " + ex.Message,
                            DebugText.LogLevel.L1_fatal,
                            true);
                    }
                    catch { }

                    // 생성자 예외는 밖으로 던집니다.
                    throw new InvalidOperationException($"AsyncLoggerWrapper 스레드 '{_loggingThread?.Name}' 시작 실패", ex);
                }
            }

            /// <summary>
            /// [생산자 메소드 - 타이머 스레드에서 호출됨]
            /// 기존과 완벽히 동일한 시그니처입니다. (병목 없음)
            /// </summary>
            public void UpdateDebugWindow(string debugString, DebugText.LogLevel logLevel = DebugText.LogLevel.L4_info, bool displayDateFlag = true)
            {
                // 3. 작업 아이템을 큐에 넣고 즉시 리턴
                _logQueue.Add(new LogItem
                {
                    DebugString = debugString,
                    LogLevel = logLevel,
                    DisplayDateFlag = displayDateFlag
                });
            }

            /// <summary>
            /// [소비자 스레드 - 모든 실제 작업을 수행]
            /// </summary>
            private void LogProcessor()
            {
                try
                {
                    foreach (LogItem item in _logQueue.GetConsumingEnumerable())
                    {
                        _realDebugText.UpdateDebugWindow(item.DebugString, item.LogLevel, item.DisplayDateFlag);
                    }
                }
                catch (Exception ex)
                {
                    // 5. [수정된 예외 로그] 래퍼 스레드 예외 발생 시
                    try
                    {
                        // 여기서 this.UpdateDebugWindow(..)를 쓰면 다시 큐에 들어가므로,
                        // _realDebugText로 '직접' 호출해야 합니다.
                        _realDebugText.UpdateDebugWindow(
                            $"[FATAL][AsyncLogger] Thread '{Thread.CurrentThread.Name}' terminated abnormally! Error: {ex.Message}",
                            DebugText.LogLevel.L1_fatal,
                            true);
                    }
                    catch
                    {
                        System.Diagnostics.Debug.WriteLine($"[FATAL][AsyncLogger] Thread '{Thread.CurrentThread.Name}' terminated. Real logger also failed.");
                    }
                }
            }
            public void Shutdown()
            {
                _logQueue.CompleteAdding();
            }
        }
    }

    public static class SHDataType
    {
        public enum DataType
        {
            INT16_TYPE = 0,
            BYTE_TYPE = 1,
            INT32_TYPE = 2,
            FLOAT_TYPE = 3,
            DOUBLE_TYPE = 4,
            INT64_TYPE = 5,
            BOOL_TYPE = 6,
            ASCII_TYPE = 7,
            NONE = 8
        }

        static public DataType TypeStringToType(string type)
        {
            type = type.ToUpper();
            DataType Result;
            switch (type)
            {
                case "DECIMAL":
                    Result = DataType.INT64_TYPE;
                    break;

                case "INT64":
                    Result = DataType.INT64_TYPE;
                    break;

                case "INT16":
                    Result = DataType.INT16_TYPE;
                    break;

                case "SHORT":
                    Result = DataType.INT16_TYPE;
                    break;

                case "INT32":
                    Result = DataType.INT32_TYPE;
                    break;

                case "INTEGER":
                    Result = DataType.INT32_TYPE;

                    break;

                case "INT":
                    Result = DataType.INT32_TYPE;

                    break;

                case "FLOAT":
                    Result = DataType.FLOAT_TYPE;
                    break;

                case "SINGLE":
                    Result = DataType.FLOAT_TYPE;

                    break;

                case "DOUBLE":
                    Result = DataType.DOUBLE_TYPE;
                    break;

                case "0":
                    Result = DataType.INT16_TYPE;
                    break;

                case "1":
                    Result = DataType.BYTE_TYPE;
                    break;

                case "2":
                    Result = DataType.INT32_TYPE;
                    break;

                case "3":
                    Result = DataType.FLOAT_TYPE;
                    break;

                case "4":
                    Result = DataType.FLOAT_TYPE;
                    break;

                case "7":
                    Result = DataType.ASCII_TYPE;
                    break;

                default:

                    Result = DataType.NONE;
                    break;
            }
            return Result;
        }
    }
}

