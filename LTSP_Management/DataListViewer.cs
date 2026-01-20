using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Windows.Forms;
using DebugWindowTextLogger;
using Microsoft.Office.Interop.Access.Dao;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LTSP_Management
{
    class DataListViewer
    {
        public Common.AsyncLoggerWrapper DebugTextBoxControl = null;
        public List<MessageObject.MessageObject> DataList;
        public bool SwapByte = true;
        public string FloatFormat = "";
        public Encoding AscEncoder = ASCIIEncoding.ASCII;

        //delegate void MyDelegate1();
        //delegate void MyDelegate2();
        byte[] DataValue = new byte[2000];

        private System.Collections.Hashtable DataDefTableTemplate;
        public ListView myListView;

        private string _mdbSource, _tableName, _savedSQL, _iniSource, _section;
        private ListViewColumnSorter myColumnSorter = new ListViewColumnSorter();

        private DBEngine dbEngine = new DBEngine();
        private Database dbList = null;

        public List<string> DataListColFName = new List<string>(), DataListColName = new List<string>(), DataListColType = new List<string>();
        private List<int> DataListColWidth = new List<int>(), DataColCharLength = new List<int>();
        private List<SHDataType.DataType> DataListColTypeDef = new List<SHDataType.DataType>();

#if DEBUG
        private Stopwatch performChecker = new Stopwatch();
#endif
        public DataListViewer(Common.AsyncLoggerWrapper myDebugText,
                            ListView targetListView,
                            string mdbSource,
                            string iniSource,
                            string sectionName,
                            string tableName,
                            string sql,
                            string templateDBSource)
        {
            try
            {
                if (myDebugText != null) DebugTextBoxControl = myDebugText;

                myListView = targetListView;
                //Listview Event Handler
                //Column sorter
                myListView.ColumnClick += new ColumnClickEventHandler(myListView_ColumnClick);
                //for saving the Column width changed
                myListView.ColumnWidthChanged += new ColumnWidthChangedEventHandler(myListView_ColumnWidthChanged);

                //Initialize template db
                DataDefTableTemplate = MessageObject.MessageObject.SetMessageObjects(templateDBSource);

                //Initialize list view columns
                _iniSource = iniSource;
                _section = sectionName;
                InitializeListViewColumnInfo(iniSource, sectionName,
                    ref DataListColFName,
                    ref DataListColName,
                    ref DataListColWidth,
                    ref DataListColType,
                    ref DataColCharLength,
                    ref DataListColTypeDef,
                    myListView);

                //Initialize list items 
                _mdbSource = mdbSource;
                _tableName = tableName;
                _savedSQL = sql;
                InitializeDataList(_savedSQL);

                //column sorter
                myListView.ListViewItemSorter = myColumnSorter;

                //Prevent filckering
                ListViewHelper.EnableDoubleBuffer(myListView);

            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
            }

        }

        public void InitializeDataList(string sql = "")
        {
            try
            {
                if (DataList == null)
                {
                    DataList = new List<MessageObject.MessageObject>();
                }
                //Read Configuration List from ACOC_CONSOLE
                dbList = dbEngine.OpenDatabase(_mdbSource);

#if DEBUG
                performChecker.Restart();
#endif

                //Get Data list from MDB file
                if (sql != "") _savedSQL = sql;
                InitializeDAODBToList(dbList, DataDefTableTemplate, ref DataList, DataListColFName, _tableName, _savedSQL);
#if DEBUG
                performChecker.Stop();
                DebugTextBoxControl.UpdateDebugWindow("InitializeDAODBToList() = " + performChecker.ElapsedMilliseconds);
#endif
#if DEBUG
                performChecker.Restart();
#endif
                //Update List view
                RefreshMessageObjectListToListView(DataList, DataListColFName, myListView);
#if DEBUG
                performChecker.Stop();
                DebugTextBoxControl.UpdateDebugWindow("RefreshMessageObjectListToListView() = " + performChecker.ElapsedMilliseconds);
#endif
            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
            }
        }

        public void UpdateValue(byte[] values, string addressField, string valueField, string typeField = "", string paraField = "")
        {
            try
            {
                int LastIndex = 0, StartIndex = GetTopItemIndex(ref LastIndex);
                int fieldIndex = 0, valueIndex = 0, typeIndex = -1, paraIndex = -1;
                LastIndex = StartIndex + LastIndex;
                if (LastIndex >= myListView.Items.Count)
                    LastIndex = myListView.Items.Count - 1;

                for (int i = 0; i < DataListColFName.Count; i++)
                {
                    if (DataListColFName[i] == addressField)
                    {
                        fieldIndex = i;
                        break;
                    }
                }
                for (int i = 0; i < DataListColFName.Count; i++)
                {
                    if (DataListColFName[i] == valueField)
                    {
                        valueIndex = i;
                        break;
                    }
                }
                if (typeField != "")
                {
                    for (int i = 0; i < DataListColFName.Count; i++)
                    {
                        if (DataListColFName[i] == typeField)
                        {
                            typeIndex = i;
                            break;
                        }
                    }
                }

                if (paraField != "")
                {
                    for (int i = 0; i < DataListColFName.Count; i++)
                    {
                        if (DataListColFName[i] == paraField)
                        {
                            paraIndex = i;
                            break;
                        }
                    }
                }

                myListView.BeginUpdate();

                for (int i = StartIndex; i <= LastIndex; i++)
                {
                    if (myListView.Items[i].SubItems[fieldIndex].Text != "")
                    {

                        string[] address = myListView.Items[i].SubItems[fieldIndex].Text.Split(Convert.ToChar("."));
                        int byteAddr = Convert.ToInt16(address[0]);
                        int bitAddr = -1;
                        SHDataType.DataType dataType;
                        int byteCount = 2;

                        if (address.Length > 1)
                        {
                            bitAddr = Convert.ToInt16(address[1]);
                            if (bitAddr < 0) bitAddr = 0;
                            if (bitAddr > 7) bitAddr = 7;
                            dataType = SHDataType.DataType.BOOL_TYPE;
                        }
                        else
                        {
                            if (typeField != "")
                            {
                                dataType = SHDataType.TypeStringToType(myListView.Items[i].SubItems[typeIndex].Text);
                            }
                            else
                            {
                                //Default Data Type
                                dataType = SHDataType.DataType.INT16_TYPE;
                                //dataType = SHDataType.DataType.BYTE_TYPE;
                            }

                            switch (dataType)
                            {
                                ////////////////////////////////////////
                                //case SHDataType.DataType.BYTE_TYPE:
                                //    byteCount = 2;
                                //    break;

                                case SHDataType.DataType.INT16_TYPE:
                                    byteCount = 2;
                                    break;

                                case SHDataType.DataType.INT32_TYPE:
                                    byteCount = 4;
                                    break;

                                case SHDataType.DataType.ASCII_TYPE:
                                    byteCount = 1;
                                    if (paraIndex != -1)
                                    {
                                        string paraValue = myListView.Items[i].SubItems[paraIndex].Text;
                                        if (paraValue != "")
                                            try { byteCount = Convert.ToInt32(myListView.Items[i].SubItems[paraIndex].Text); } catch { }

                                    }

                                    break;

                                case SHDataType.DataType.FLOAT_TYPE:
                                    byteCount = 4;
                                    break;

                                case SHDataType.DataType.NONE:
                                    byteCount = 2;
                                    break;
                            }
                        }

                        //Get Value
                        byte[] targetBytes = new byte[byteCount];
                        if (dataType != SHDataType.DataType.ASCII_TYPE && dataType != SHDataType.DataType.BYTE_TYPE)
                        {

                            if (SwapByte)
                            {
                                targetBytes[0] = values[byteAddr + 1];
                                targetBytes[1] = values[byteAddr];

                                if (byteCount == 4)
                                {
                                    targetBytes[2] = values[byteAddr + 3];
                                    targetBytes[3] = values[byteAddr + 2];
                                }
                            }
                            else
                            {
                                targetBytes[0] = values[byteAddr];
                                targetBytes[1] = values[byteAddr + 1];

                                if (byteCount == 4)
                                {
                                    targetBytes[2] = values[byteAddr + 2];
                                    targetBytes[3] = values[byteAddr + 3];
                                }
                            }
                        }

                        //Get Value
                        string value = ""; byte temp0; byte temp1;
                        switch (dataType)
                        {
                            case SHDataType.DataType.BOOL_TYPE:
                                //short shortValue = BitConverter.ToInt16(targetBytes, 0);
                                if (((values[byteAddr] >> bitAddr) & 1) == 1)
                                    value = "1";
                                else
                                    value = "0";
                                break;

                            case SHDataType.DataType.ASCII_TYPE:
                                Array.Copy(values, byteAddr, targetBytes, 0, byteCount);
                                value = System.Text.Encoding.ASCII.GetString(targetBytes);
                                break;

                            case SHDataType.DataType.INT16_TYPE:
                                value = BitConverter.ToInt16(targetBytes, 0).ToString();
                                break;

                            case SHDataType.DataType.INT32_TYPE:
                                temp0 = targetBytes[0]; temp1 = targetBytes[1];
                                targetBytes[0] = targetBytes[2];
                                targetBytes[1] = targetBytes[3];
                                targetBytes[2] = temp0;
                                targetBytes[3] = temp1;

                                value = BitConverter.ToInt32(targetBytes, 0).ToString();
                                break;

                            case SHDataType.DataType.FLOAT_TYPE:
                                temp0 = targetBytes[0]; temp1 = targetBytes[1];
                                targetBytes[0] = targetBytes[2];
                                targetBytes[1] = targetBytes[3];
                                targetBytes[2] = temp0;
                                targetBytes[3] = temp1;
                                value = BitConverter.ToSingle(targetBytes, 0).ToString(FloatFormat);
                                break;

                            case SHDataType.DataType.NONE:
                                value = BitConverter.ToInt16(targetBytes, 0).ToString();
                                break;

                            case SHDataType.DataType.BYTE_TYPE:
                                value = values[byteAddr].ToString();
                                break;

                        }

                        myListView.Items[i].SubItems[valueIndex].Text = value;
                    }
                }
                myListView.EndUpdate();
            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
            }
        }

        //Initialize List variable from ACOC DB table
        public void InitializeDAODBToList(Database targetDB,
                                                    System.Collections.Hashtable DbMessageTemplate,
                                                    ref List<MessageObject.MessageObject> listVariable,
                                                    List<string> fieldsName,
                                                    string tableName,
                                                    string sql,
                                                    bool AddList = false)
        {
            Recordset TargetReader = targetDB.OpenRecordset(sql);
            try
            {

                if (TargetReader != null)
                {
                    List<MessageObject.MessageObject> DBMessageList = new List<MessageObject.MessageObject>();
                    TargetReader.MoveLast();
                    TargetReader.MoveFirst();
                    if (TargetReader.RecordCount > 0)
                    {
                        while (!TargetReader.EOF)
                        {
                            MessageObject.MessageObject Item = GetMessageObject(DbMessageTemplate, tableName);
                            for (int i = 0; i < fieldsName.Count; i++)
                            {
                                if (!DBNull.Value.Equals(TargetReader.Fields[fieldsName[i]].Value))
                                {
                                    Item.SetFieldValue(fieldsName[i], TargetReader.Fields[fieldsName[i]].Value);
                                }
                            }
                            DBMessageList.Add(Item);
                            TargetReader.MoveNext();
                        }
                    }
                    TargetReader.Close();

                    if (AddList)
                    {
                        foreach (MessageObject.MessageObject Item in DBMessageList)
                            listVariable.Add(Item);
                    }
                    else
                    {
                        if (listVariable.Count != 0) listVariable.Clear();
                        listVariable = DBMessageList;
                    }

                }
                else
                {
                    if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow("ERR: Initialization list variable of " + tableName + " : No records in table or cannot connect DB Server!");
                }

            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
            }

        }

        private MessageObject.MessageObject GetMessageObject(System.Collections.Hashtable MessageTemplate, string MessageID)
        {
            MessageObject.MessageObject TargetMessage;
            if (MessageTemplate.Contains(MessageID))
            {
                TargetMessage = (MessageObject.MessageObject)MessageTemplate[MessageID];
                TargetMessage = (MessageObject.MessageObject)TargetMessage.Clone();
                return TargetMessage;
            }
            else
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow("Message ID =" + MessageID + " Not found in " + MessageTemplate.ToString());
                return null;
            }

        }

        private bool InitializeListViewColumnInfo(string iniSource, string section,
             ref List<string> listColFName,
             ref List<string> listColName,
             ref List<int> listColWidth,
             ref List<string> listColType,
             ref List<int> listCharLength,
             ref List<SHDataType.DataType> listColDataTypeDef,
             ListView targetListView)
        {
            try
            {
                Common.IniUtil IniCtl = new Common.IniUtil(iniSource);
                //Job List Column Configuration
                int index = 1;

                listColFName.Clear();
                listColName.Clear();
                listColWidth.Clear();
                listColType.Clear();
                listCharLength.Clear();
                listColDataTypeDef.Clear();

                while (true)
                {
                    string value = IniCtl.GetIniValue(section, "Column(" + index + ")", "");
                    if (value == "") break;

                    string[] strArray = value.Split(Convert.ToChar(";"));
                    if (strArray.Length >= 4)
                    {
                        listColName.Add(strArray[0]);
                        listColFName.Add(strArray[1]);
                        listColWidth.Add(Convert.ToInt32(strArray[2]));
                        listColType.Add(strArray[3]);
                        listCharLength.Add(Convert.ToInt32(strArray[4]));
                        listColDataTypeDef.Add(SHDataType.TypeStringToType(strArray[3]));
                    }
                    index++;
                }
                //Initialize listview 
                //Listview
                targetListView.Clear();
                // Set the view to show details.
                targetListView.View = View.Details;
                // Allow the user to edit item text.
                //listView1.LabelEdit = true;
                // Allow the user to rearrange columns.
                targetListView.AllowColumnReorder = true;
                // Display check boxes.
                //listView1.CheckBoxes = true;
                // Select the item and subitems when selection is made.
                targetListView.FullRowSelect = true;
                // Display grid lines.
                targetListView.GridLines = true;
                targetListView.Sorting = SortOrder.None;

                for (int i = 0; i < listColName.Count; i++)
                {
                    targetListView.Columns.Add(listColName[i] + " [" + listColFName[i] + "]", listColWidth[i]);
                    targetListView.Columns[i].Width = listColWidth[i];
                }

                return true;
            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
                return false;
            }
        }

        private void RefreshMessageObjectListToListView(List<MessageObject.MessageObject> dbList, List<string> colFieldName, ListView listView)
        {
            try
            {

                //listView.Visible = false;
                ListViewItem[] newItems = new ListViewItem[dbList.Count];


                for (int count = 0; count < dbList.Count; count++) //foreach (MessageObject.MessageObject Item in dbList)
                {


                    string FName = colFieldName[0];//.Substring(1, colFieldName[0].Length - 2);
                    ListViewItem NewItem = new ListViewItem(dbList[count].GetFieldValue(FName).ToString()); //RcvRS.Fields[CDISViewerMain.JobListColFName[0]].Value.ToString());
                    for (int i = 1; i < colFieldName.Count; i++)
                    {
                        FName = colFieldName[i];//.Substring(1, colFieldName[i].Length - 2);
                        Object value = dbList[count].GetFieldValue(FName);
                        if (value == null)
                        {
                            NewItem.SubItems.Add("");
                        }
                        else
                        {
                            NewItem.SubItems.Add(dbList[count].GetFieldValue(FName).ToString());
                        }

                    }
                    newItems[count] = NewItem;
                }

                ListViewColumnSorter tempValue = (ListViewColumnSorter)listView.ListViewItemSorter;
                listView.ListViewItemSorter = null;
                listView.BeginUpdate();
                listView.Items.Clear();
                listView.Items.AddRange(newItems);
                listView.EndUpdate();
                listView.ListViewItemSorter = tempValue;
            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
            }
        }

        private void SetColWidth(int Index, int ColWidth, string iniSource, string section,
            List<string> listColFName,
            List<string> listColName,
            ref List<int> listColWidth,
            List<string> listColType,
            List<int> listCharLength)
        {
            try
            {
                listColWidth[Index] = ColWidth;
                Common.IniUtil IniCtl = new Common.IniUtil(iniSource);
                IniCtl.SetIniValue(section, "Column(" + (Index + 1) + ")", listColName[Index] + ";" + listColFName[Index]
                    + ";" + listColWidth[Index].ToString()
                    + ";" + listColType[Index].ToString()
                    + ";" + listCharLength[Index].ToString());
            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
            }

        }

        private void RunColumnSorter(System.Windows.Forms.ColumnClickEventArgs e, ListViewColumnSorter lvColumnSorter, System.Windows.Forms.ListView listViewCtl)
        {
            // Determine if clicked column is already the column that is being sorted.
            if (e.Column == lvColumnSorter.SortColumn)
            {
                // Reverse the current sort direction for this column.
                if (lvColumnSorter.Order == System.Windows.Forms.SortOrder.Ascending)
                {
                    lvColumnSorter.Order = System.Windows.Forms.SortOrder.Descending;
                }
                else
                {
                    lvColumnSorter.Order = System.Windows.Forms.SortOrder.Ascending;
                }
            }
            else
            {
                // Set the column number that is to be sorted; default to ascending.
                lvColumnSorter.SortColumn = e.Column;
                lvColumnSorter.Order = System.Windows.Forms.SortOrder.Ascending;
            }

            // Perform the sort with these new sort options.
            listViewCtl.Sort();
            lvColumnSorter.SortType = SHDataType.DataType.NONE;
        }

        public int GetTopItemIndex(ref int visibleLength)
        {
            try
            {
                //Visible Length 
                visibleLength = myListView.Height / myListView.GetItemRect(0).Height;

                int Result = 0;
                foreach (ListViewItem Item in myListView.Items)
                {
                    if (Item == myListView.TopItem)
                    {
                        break;
                    }
                    Result++;
                }
                return Result;
            }
            catch (Exception ex)
            {

                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
                return 0;
            }
        }

        //
        //Listview Event Handlers
        //
        private void myListView_ColumnWidthChanged(object sender, ColumnWidthChangedEventArgs e)
        {
            try
            {
                SetColWidth(e.ColumnIndex, myListView.Columns[e.ColumnIndex].Width, _iniSource, _section, DataListColFName, DataListColName, ref DataListColWidth, DataListColType, DataColCharLength);
            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
            }

        }

        private void myListView_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            try
            {
                myColumnSorter.SortType = DataListColTypeDef[e.Column];

                RunColumnSorter(e, myColumnSorter, myListView);
            }
            catch (Exception ex)
            {
                if (DebugTextBoxControl != null) DebugTextBoxControl.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
            }
        }

        //
        // Block the flickering of Listview control when updating
        //
        public enum ListViewExtendedStyles
        {
            /// <summary>
            /// LVS_EX_GRIDLINES
            /// </summary>
            GridLines = 0x00000001,
            /// <summary>
            /// LVS_EX_SUBITEMIMAGES
            /// </summary>
            SubItemImages = 0x00000002,
            /// <summary>
            /// LVS_EX_CHECKBOXES
            /// </summary>
            CheckBoxes = 0x00000004,
            /// <summary>
            /// LVS_EX_TRACKSELECT
            /// </summary>
            TrackSelect = 0x00000008,
            /// <summary>
            /// LVS_EX_HEADERDRAGDROP
            /// </summary>
            HeaderDragDrop = 0x00000010,
            /// <summary>
            /// LVS_EX_FULLROWSELECT
            /// </summary>
            FullRowSelect = 0x00000020,
            /// <summary>
            /// LVS_EX_ONECLICKACTIVATE
            /// </summary>
            OneClickActivate = 0x00000040,
            /// <summary>
            /// LVS_EX_TWOCLICKACTIVATE
            /// </summary>
            TwoClickActivate = 0x00000080,
            /// <summary>
            /// LVS_EX_FLATSB
            /// </summary>
            FlatsB = 0x00000100,
            /// <summary>
            /// LVS_EX_REGIONAL
            /// </summary>
            Regional = 0x00000200,
            /// <summary>
            /// LVS_EX_INFOTIP
            /// </summary>
            InfoTip = 0x00000400,
            /// <summary>
            /// LVS_EX_UNDERLINEHOT
            /// </summary>
            UnderlineHot = 0x00000800,
            /// <summary>
            /// LVS_EX_UNDERLINECOLD
            /// </summary>
            UnderlineCold = 0x00001000,
            /// <summary>
            /// LVS_EX_MULTIWORKAREAS
            /// </summary>
            MultilWorkAreas = 0x00002000,
            /// <summary>
            /// LVS_EX_LABELTIP
            /// </summary>
            LabelTip = 0x00004000,
            /// <summary>
            /// LVS_EX_BORDERSELECT
            /// </summary>
            BorderSelect = 0x00008000,
            /// <summary>
            /// LVS_EX_DOUBLEBUFFER
            /// </summary>
            DoubleBuffer = 0x00010000,
            /// <summary>
            /// LVS_EX_HIDELABELS
            /// </summary>
            HideLabels = 0x00020000,
            /// <summary>
            /// LVS_EX_SINGLEROW
            /// </summary>
            SingleRow = 0x00040000,
            /// <summary>
            /// LVS_EX_SNAPTOGRID
            /// </summary>
            SnapToGrid = 0x00080000,
            /// <summary>
            /// LVS_EX_SIMPLESELECT
            /// </summary>
            SimpleSelect = 0x00100000
        }

        public enum ListViewMessages
        {
            First = 0x1000,
            SetExtendedStyle = (First + 54),
            GetExtendedStyle = (First + 55),
        }


        /// Contains helper methods to change extended styles on ListView, including enabling double buffering.
        /// Based on Giovanni Montrone's article on <see cref="http://www.codeproject.com/KB/list/listviewxp.aspx"/>

        public class ListViewHelper
        {
            private ListViewHelper()
            {
            }

            [DllImport("user32.dll", CharSet = CharSet.Auto)]
            private static extern int SendMessage(IntPtr handle, int messg, int wparam, int lparam);

            public static void SetExtendedStyle(Control control, ListViewExtendedStyles exStyle)
            {
                ListViewExtendedStyles styles;
                styles = (ListViewExtendedStyles)SendMessage(control.Handle, (int)ListViewMessages.GetExtendedStyle, 0, 0);
                styles |= exStyle;
                SendMessage(control.Handle, (int)ListViewMessages.SetExtendedStyle, 0, (int)styles);
            }

            public static void EnableDoubleBuffer(Control control)
            {
                ListViewExtendedStyles styles;
                // read current style
                styles = (ListViewExtendedStyles)SendMessage(control.Handle, (int)ListViewMessages.GetExtendedStyle, 0, 0);
                // enable double buffer and border select
                styles |= ListViewExtendedStyles.DoubleBuffer | ListViewExtendedStyles.BorderSelect;
                // write new style
                SendMessage(control.Handle, (int)ListViewMessages.SetExtendedStyle, 0, (int)styles);
            }
            public static void DisableDoubleBuffer(Control control)
            {
                ListViewExtendedStyles styles;
                // read current style
                styles = (ListViewExtendedStyles)SendMessage(control.Handle, (int)ListViewMessages.GetExtendedStyle, 0, 0);
                // disable double buffer and border select
                styles -= styles & ListViewExtendedStyles.DoubleBuffer;
                styles -= styles & ListViewExtendedStyles.BorderSelect;
                // write new style
                SendMessage(control.Handle, (int)ListViewMessages.SetExtendedStyle, 0, (int)styles);
            }
        }
    }
}
