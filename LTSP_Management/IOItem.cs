using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections;
using DebugWindowTextLogger;
using Microsoft.Office.Interop.Access.Dao;

namespace LTSP_Management
{
    class IOItems
    {
        static public Hashtable SetIOItems(string mdbSCIMSIOSource, byte[] dataByteArray, byte[] dataPrevByteArray, string sql, Common.AsyncLoggerWrapper DebugTextBox)
        {
            try
            {
                Hashtable IOItems = new Hashtable();

                DBEngine dbIOEngine = new DBEngine();
                Database dbSCIMSIO = dbIOEngine.OpenDatabase(mdbSCIMSIOSource);
                Recordset rsSCIMSIO = dbSCIMSIO.OpenRecordset(sql);


                if (rsSCIMSIO.RecordCount > 0)
                {
                    rsSCIMSIO.MoveLast();
                    rsSCIMSIO.MoveFirst();
                    while (!rsSCIMSIO.EOF)
                    {
                        if (!DBNull.Value.Equals(rsSCIMSIO.Fields["PLCSymbol"].Value) && !DBNull.Value.Equals(rsSCIMSIO.Fields["SCIMSAddr"].Value))
                        {
                            short dataType = 0;
                            if (DBNull.Value.Equals(rsSCIMSIO.Fields["DataType"].Value))
                                dataType = 0;
                            else
                                dataType = (short)rsSCIMSIO.Fields["DataType"].Value;

                            string param = "";

                            if (!DBNull.Value.Equals(rsSCIMSIO.Fields["Remark"].Value))
                                param = (string)rsSCIMSIO.Fields["Remark"].Value;


                            IOItem Item = new IOItem((string)rsSCIMSIO.Fields["PLCSymbol"].Value,
                                dataByteArray,
                                dataPrevByteArray,
                                (string)rsSCIMSIO.Fields["SCIMSAddr"].Value,
                                dataType,
                                param,
                                DebugTextBox);

                            IOItems.Add((string)rsSCIMSIO.Fields["PLCSymbol"].Value, Item);
                        }
                        rsSCIMSIO.MoveNext();
                    }
                }
                return IOItems;
            }
            catch (Exception ex)
            {
                if (DebugTextBox != null) DebugTextBox.UpdateDebugWindow(ex.Message + ":" + ex.StackTrace);
                return null;
            }
        }

        static public void IORemapping(Hashtable src, Hashtable dest)
        {
            foreach (DictionaryEntry destItem in dest)
            {
                IOItem destIOItem = (IOItem)destItem.Value;
                object value = GetValue(src, destIOItem.PLCSymbol);
                if (value != null)
                    destIOItem.SetValue(value);
            }
        }

        static public IOItem GetIOItem(Hashtable Items, string key)
        {
            IOItem value = null;

            if (Items.Contains(key))
                value = (IOItem)Items[key];

            return value;
        }

        static public IOItem IsRisingEdge(Hashtable Items, string key)
        {
            IOItem value = GetIOItem(Items, key);
            if (value != null && value.DataType == SHDataType.DataType.BOOL_TYPE)
            {
                object result = value.IsValueChanged();
                if (result != null)
                {
                    if ((bool)result != true) value = null;
                }
                else
                {
                    value = null;
                }


            }
            else
                value = null;

            return value;
        }


        static public IOItem IsFallingEdge(Hashtable Items, string key)
        {
            IOItem value = GetIOItem(Items, key);
            if (value != null && value.DataType == SHDataType.DataType.BOOL_TYPE)
            {
                object result = value.IsValueChanged();
                if (result != null)
                {
                    if ((bool)result != false) value = null;
                }
                else
                {
                    //Not changed
                    value = null;
                }

            }
            else
                value = null;

            return value;
        }

        static public IOItem IsValueChanged(Hashtable Items, string key)
        {
            IOItem value = GetIOItem(Items, key);
            if (value != null)// && value.DataType != SHDataType.DataType.BOOL_TYPE)
            {
                object result = value.IsValueChanged();
                if (result == null) value = null;

            }
            else
                value = null;

            return value;
        }

        static public object GetValue(Hashtable Items, string key)
        {

            object value = null;

            if (Items.Contains(key))
            {
                IOItem item = null;
                item = (IOItem)Items[key];
                value = item.GetValue();
            }
            else
            {
                if (Form1.DebugTextBox != null) Form1.DebugTextBox.UpdateDebugWindow("Key=" + key + " Not found:GetValue");
            }

            return value;
        }

        static public bool SetValue(Hashtable Items, string key, object value)
        {
            bool processed = false;
            IOItem item = null;
            if (Items.Contains(key))
            {
                item = (IOItem)Items[key];
                item.SetValue(value);
                processed = true;
            }
            else
            {
                if (Form1.DebugTextBox != null) Form1.DebugTextBox.UpdateDebugWindow("Key=" + key + " Not found:SetValue");
                //Debug.WriteLine("Key=" + key + " Not found:SetValue");
            }
            return processed;
        }
    }
    public class IOItem
    {
        private int _bAddr, _byteAddress;
        public string PLCSymbol = "";
        public byte[] ByteArray, PrevByteArray;
        public Common.AsyncLoggerWrapper DebugTextBox;
        public bool DebugTextEnable = true;
        private SHDataType.DataType _datatype;
        public bool ByteSwap = true;
        public int ASCIILength = 1;

        private byte[] GetTargetBytes()
        {
            byte[] bArray = null;
            switch (_datatype)
            {
                case SHDataType.DataType.BOOL_TYPE:
                    bArray = new byte[2];
                    break;

                case SHDataType.DataType.BYTE_TYPE:
                    bArray = new byte[2];
                    break;

                case SHDataType.DataType.INT16_TYPE:
                    bArray = new byte[2];
                    break;

                case SHDataType.DataType.INT32_TYPE:
                    bArray = new byte[4];
                    break;

                case SHDataType.DataType.FLOAT_TYPE:
                    bArray = new byte[4];
                    break;

                case SHDataType.DataType.ASCII_TYPE:
                    bArray = new byte[ASCIILength];
                    break;
            }

            try
            {
                switch (_datatype)
                {
                    case SHDataType.DataType.BOOL_TYPE:
                        if (ByteSwap)
                        {
                            bArray[0] = ByteArray[_byteAddress + 1];
                            bArray[1] = ByteArray[_byteAddress];
                        }
                        else
                        {
                            bArray[0] = ByteArray[_byteAddress];
                            bArray[1] = ByteArray[_byteAddress + 1];
                        }
                        break;

                    //case SHDataType.DataType.BYTE_TYPE:
                    //    if (ByteSwap)
                    //    {
                    //        bArray[0] = ByteArray[_byteAddress + 1];
                    //        bArray[1] = ByteArray[_byteAddress];
                    //    }
                    //    else
                    //    {
                    //        bArray[0] = ByteArray[_byteAddress];
                    //        bArray[1] = ByteArray[_byteAddress + 1];
                    //    }
                    //    break;


                    case SHDataType.DataType.INT16_TYPE:
                        if (ByteSwap)
                        {
                            bArray[0] = ByteArray[_byteAddress + 1];
                            bArray[1] = ByteArray[_byteAddress];
                        }
                        else
                        {
                            bArray[0] = ByteArray[_byteAddress];
                            bArray[1] = ByteArray[_byteAddress + 1];
                        }

                        break;

                    case SHDataType.DataType.INT32_TYPE:
                        if (ByteSwap)
                        {
                            bArray[0] = ByteArray[_byteAddress + 3];
                            bArray[1] = ByteArray[_byteAddress + 2];
                            bArray[2] = ByteArray[_byteAddress + 1];
                            bArray[3] = ByteArray[_byteAddress + 0];
                        }
                        else
                        {
                            bArray[0] = ByteArray[_byteAddress + 0];
                            bArray[1] = ByteArray[_byteAddress + 1];
                            bArray[2] = ByteArray[_byteAddress + 2];
                            bArray[3] = ByteArray[_byteAddress + 3];

                        }

                        break;

                    case SHDataType.DataType.FLOAT_TYPE:
                        if (ByteSwap)
                        {
                            bArray[0] = ByteArray[_byteAddress + 3];
                            bArray[1] = ByteArray[_byteAddress + 2];
                            bArray[2] = ByteArray[_byteAddress + 1];
                            bArray[3] = ByteArray[_byteAddress + 0];
                        }
                        else
                        {
                            bArray[0] = ByteArray[_byteAddress + 0];
                            bArray[1] = ByteArray[_byteAddress + 1];
                            bArray[2] = ByteArray[_byteAddress + 2];
                            bArray[3] = ByteArray[_byteAddress + 3];
                        }

                        break;

                    case SHDataType.DataType.ASCII_TYPE:
                        Array.Copy(ByteArray, _byteAddress, bArray, 0, ASCIILength);
                        break;
                }
                return bArray;
            }
            catch (Exception ex)
            {
                if (DebugTextBox != null && DebugTextEnable) DebugTextBox.UpdateDebugWindow("Item Err:Item=" + PLCSymbol + ":" + ex.Message + ":" + ex.StackTrace);
                return bArray;
            }
        }
        private byte[] GetTargetPrevBytes()
        {
            byte[] bArray = null;
            switch (_datatype)
            {
                case SHDataType.DataType.BOOL_TYPE:
                    bArray = new byte[2];
                    break;

                case SHDataType.DataType.BYTE_TYPE:
                    bArray = new byte[2];
                    break;

                case SHDataType.DataType.INT16_TYPE:
                    bArray = new byte[2];
                    break;

                case SHDataType.DataType.INT32_TYPE:
                    bArray = new byte[4];
                    break;

                case SHDataType.DataType.FLOAT_TYPE:
                    bArray = new byte[4];
                    break;

                case SHDataType.DataType.ASCII_TYPE:
                    bArray = new byte[ASCIILength];
                    break;
            }

            try
            {
                switch (_datatype)
                {
                    case SHDataType.DataType.BOOL_TYPE:
                        if (ByteSwap)
                        {
                            bArray[0] = PrevByteArray[_byteAddress + 1];
                            bArray[1] = PrevByteArray[_byteAddress];
                        }
                        else
                        {
                            bArray[0] = PrevByteArray[_byteAddress];
                            bArray[1] = PrevByteArray[_byteAddress + 1];
                        }
                        break;

                    //case SHDataType.DataType.BYTE_TYPE:
                    //    if (ByteSwap)
                    //    {
                    //        bArray[0] = PrevByteArray[_byteAddress + 1];
                    //        bArray[1] = PrevByteArray[_byteAddress];
                    //    }
                    //    else
                    //    {
                    //        bArray[0] = PrevByteArray[_byteAddress];
                    //        bArray[1] = PrevByteArray[_byteAddress + 1];
                    //    }
                    //    break;


                    case SHDataType.DataType.INT16_TYPE:
                        if (ByteSwap)
                        {
                            bArray[0] = PrevByteArray[_byteAddress + 1];
                            bArray[1] = PrevByteArray[_byteAddress];
                        }
                        else
                        {
                            bArray[0] = PrevByteArray[_byteAddress];
                            bArray[1] = PrevByteArray[_byteAddress + 1];
                        }

                        break;

                    case SHDataType.DataType.INT32_TYPE:
                        if (ByteSwap)
                        {
                            bArray[0] = PrevByteArray[_byteAddress + 3];
                            bArray[1] = PrevByteArray[_byteAddress + 2];
                            bArray[2] = PrevByteArray[_byteAddress + 1];
                            bArray[3] = PrevByteArray[_byteAddress + 0];
                        }
                        else
                        {
                            bArray[0] = PrevByteArray[_byteAddress + 0];
                            bArray[1] = PrevByteArray[_byteAddress + 1];
                            bArray[2] = PrevByteArray[_byteAddress + 2];
                            bArray[3] = PrevByteArray[_byteAddress + 3];

                        }

                        break;

                    case SHDataType.DataType.FLOAT_TYPE:
                        if (ByteSwap)
                        {
                            bArray[0] = PrevByteArray[_byteAddress + 3];
                            bArray[1] = PrevByteArray[_byteAddress + 2];
                            bArray[2] = PrevByteArray[_byteAddress + 1];
                            bArray[3] = PrevByteArray[_byteAddress + 0];
                        }
                        else
                        {
                            bArray[0] = PrevByteArray[_byteAddress + 0];
                            bArray[1] = PrevByteArray[_byteAddress + 1];
                            bArray[2] = PrevByteArray[_byteAddress + 2];
                            bArray[3] = PrevByteArray[_byteAddress + 3];
                        }

                        break;

                    case SHDataType.DataType.ASCII_TYPE:
                        Array.Copy(PrevByteArray, _byteAddress, bArray, 0, ASCIILength);
                        break;
                }
                return bArray;
            }
            catch (Exception ex)
            {
                if (DebugTextBox != null && DebugTextEnable) DebugTextBox.UpdateDebugWindow("Item Err:Item=" + PLCSymbol + ":" + ex.Message + ":" + ex.StackTrace);
                return bArray;
            }
        }
        public SHDataType.DataType DataType
        {
            get { return _datatype; }

        }

        public IOItem(string plcSymbol, byte[] values, byte[] prevValues, string address, short dataType, string param, Common.AsyncLoggerWrapper debugTextBox)
        {
            try
            {
                DebugTextBox = debugTextBox;
                PLCSymbol = plcSymbol;
                ByteArray = values;
                PrevByteArray = prevValues;
                // param = "";
                //Set Address
                string[] addressArray = address.Split(Convert.ToChar("."));
                ByteAddress = Convert.ToInt32(addressArray[0]);
                if (addressArray.Length > 1)
                {
                    BitAddress = Convert.ToInt32(addressArray[1]);
                }
                else
                {
                    BitAddress = -1;
                }

                //Set Type
                if (BitAddress != -1)
                    _datatype = SHDataType.DataType.BOOL_TYPE;
                else
                {
                    if (DBNull.Value.Equals(dataType))
                    {
                        _datatype = SHDataType.DataType.INT16_TYPE;
                    }
                    else
                    {
                        switch (dataType)
                        {
                            case 0:
                                _datatype = SHDataType.DataType.INT16_TYPE;
                                break;

                            case 1:
                                _datatype = SHDataType.DataType.BYTE_TYPE;
                                break;

                            case 2:
                                _datatype = SHDataType.DataType.INT32_TYPE;
                                break;

                            case 3:
                                _datatype = SHDataType.DataType.FLOAT_TYPE;
                                break;

                            case 4:
                                //Double is not supported yet!!
                                _datatype = SHDataType.DataType.FLOAT_TYPE;
                                break;

                            case 7:
                                _datatype = SHDataType.DataType.ASCII_TYPE;
                                if (param != "")
                                {
                                    ASCIILength = Convert.ToInt32(param);
                                    if (ASCIILength <= 0)
                                        ASCIILength = 1;
                                }

                                break;

                            default:
                                _datatype = SHDataType.DataType.INT16_TYPE;
                                break;
                        }
                    }
                }


            }
            catch (Exception ex)
            {
                if (DebugTextBox != null && DebugTextEnable) DebugTextBox.UpdateDebugWindow("Item Err:Item=" + plcSymbol + ":" + ex.Message + ":" + ex.StackTrace);
            }
        }

        public object IsValueChanged()
        {
            try
            {
                object Result = GetValue();
                object ResultPrev = GetPrevValue();
                if (Result != null)
                {
                    switch (_datatype)
                    {
                        case SHDataType.DataType.BOOL_TYPE:
                            bool bResult = (bool)Result, bResultPrev = (bool)ResultPrev;

                            if (bResult == bResultPrev) Result = null;

                            break;

                        case SHDataType.DataType.BYTE_TYPE:
                            byte byteResult = (byte)Result, byteResultPrev = (byte)ResultPrev;

                            if (byteResult == byteResultPrev) Result = null;
                            break;

                        case SHDataType.DataType.INT16_TYPE:
                            short S_Result = (short)Result, S_ResultPrev = (short)ResultPrev;
                            if (S_Result == S_ResultPrev) Result = null;
                            break;

                        case SHDataType.DataType.INT32_TYPE:
                            int I_Result = (int)Result, I_ResultPrev = (int)ResultPrev;
                            if (I_Result == I_ResultPrev) Result = null;
                            break;

                        case SHDataType.DataType.FLOAT_TYPE:

                            float F_Result = (float)Result, F_ResultPrev = (float)ResultPrev;
                            if (F_Result == F_ResultPrev) Result = null;
                            break;
                        case SHDataType.DataType.ASCII_TYPE:

                            string string_Result = (string)Result, string_ResultPrev = (string)ResultPrev;
                            if (string_Result == string_ResultPrev) Result = null;
                            break;
                    }
                }
                return Result;
            }
            catch (Exception ex)
            {
                if (DebugTextBox != null && DebugTextEnable) DebugTextBox.UpdateDebugWindow("Item Err:Item=" + PLCSymbol + ":" + ex.Message + ":" + ex.StackTrace);
                return null;
            }
        }
        public object GetValue()
        {
            try
            {
                object Result = null;

                switch (_datatype)
                {
                    case SHDataType.DataType.BOOL_TYPE:
                        byte value = ByteArray[_byteAddress];

                        if (((value >> _bAddr) & (byte)1) == 1)
                            Result = true;
                        else
                            Result = false;

                        break;

                    case SHDataType.DataType.BYTE_TYPE:
                        Result = ByteArray[_byteAddress];
                        break;

                    case SHDataType.DataType.INT16_TYPE:
                        Result = BitConverter.ToInt16(GetTargetBytes(), 0);
                        break;

                    case SHDataType.DataType.INT32_TYPE:
                        Result = BitConverter.ToInt32(GetTargetBytes(), 0);
                        break;

                    case SHDataType.DataType.FLOAT_TYPE:
                        Result = BitConverter.ToSingle(GetTargetBytes(), 0);
                        break;
                    case SHDataType.DataType.ASCII_TYPE:
                        Result = System.Text.Encoding.ASCII.GetString(GetTargetBytes());
                        break;
                }
                return Result;
            }
            catch (Exception ex)
            {
                if (DebugTextBox != null && DebugTextEnable) DebugTextBox.UpdateDebugWindow("Item Err:Item=" + PLCSymbol + ":" + ex.Message + ":" + ex.StackTrace);
                return null;
            }
        }

        public object GetPrevValue()
        {
            try
            {
                object Result = null;

                switch (_datatype)
                {
                    case SHDataType.DataType.BOOL_TYPE:
                        byte value = PrevByteArray[_byteAddress];

                        if (((value >> _bAddr) & (byte)1) == 1)
                            Result = true;
                        else
                            Result = false;

                        break;

                    case SHDataType.DataType.BYTE_TYPE:
                        Result = PrevByteArray[_byteAddress];
                        break;

                    case SHDataType.DataType.INT16_TYPE:
                        Result = BitConverter.ToInt16(GetTargetPrevBytes(), 0);
                        break;

                    case SHDataType.DataType.INT32_TYPE:
                        Result = BitConverter.ToInt32(GetTargetPrevBytes(), 0);
                        break;

                    case SHDataType.DataType.FLOAT_TYPE:
                        Result = BitConverter.ToSingle(GetTargetPrevBytes(), 0);
                        break;
                    case SHDataType.DataType.ASCII_TYPE:
                        Result = System.Text.Encoding.ASCII.GetString(GetTargetPrevBytes());
                        break;
                }
                return Result;
            }
            catch (Exception ex)
            {
                if (DebugTextBox != null && DebugTextEnable) DebugTextBox.UpdateDebugWindow("Item (GetPrevValue()) Err:Item=" + PLCSymbol + ":" + ex.Message + ":" + ex.StackTrace);
                return null;
            }
        }

        public void SetValue(object value)
        {
            try
            {
                //Save previous value to prevArray
                object prevValue = GetValue();
                SetPrevValue(prevValue);

                byte[] targetArray = null;
                switch (_datatype)
                {
                    case SHDataType.DataType.BOOL_TYPE:

                        byte targetValue = ByteArray[_byteAddress];
                        byte refValue = (byte)(1 << _bAddr);
                        if ((bool)value)
                        {
                            targetValue = (byte)(targetValue | refValue);
                        }
                        else
                        {
                            refValue = (byte)~refValue;
                            targetValue = (byte)(targetValue & refValue);
                        }
                        ByteArray[_byteAddress] = targetValue;

                        break;

                    case SHDataType.DataType.BYTE_TYPE:
                        ByteArray[_byteAddress] = (byte)value;
                        break;

                    case SHDataType.DataType.INT16_TYPE:

                        targetArray = BitConverter.GetBytes((short)value);

                        break;

                    case SHDataType.DataType.INT32_TYPE:
                        targetArray = BitConverter.GetBytes((int)value);

                        break;

                    case SHDataType.DataType.FLOAT_TYPE:
                        targetArray = BitConverter.GetBytes((float)value);

                        break;

                    case SHDataType.DataType.ASCII_TYPE:
                        string targetString = (string)value;
                        if (targetString.Length > ASCIILength)
                            targetString = targetString.Substring(0, ASCIILength);
                        else if (targetString.Length < ASCIILength)
                        {
                            targetString = targetString.PadRight(ASCIILength - targetString.Length);
                        }
                        targetArray = ASCIIEncoding.ASCII.GetBytes(targetString);
                        Array.Copy(targetArray, 0, ByteArray, _byteAddress, targetArray.Length);
                        targetArray = null;
                        break;

                }

                if (targetArray != null)
                {
                    if (ByteSwap)
                    {
                        ByteArray[_byteAddress + 1] = targetArray[0];
                        ByteArray[_byteAddress] = targetArray[1];
                        if (targetArray.Length == 4)
                        {
                            ByteArray[_byteAddress + 3] = targetArray[2];
                            ByteArray[_byteAddress + 2] = targetArray[3];
                        }
                    }
                    else
                    {
                        ByteArray[_byteAddress] = targetArray[0];
                        ByteArray[_byteAddress + 1] = targetArray[1];
                        if (targetArray.Length == 4)
                        {
                            ByteArray[_byteAddress + 2] = targetArray[2];
                            ByteArray[_byteAddress + 3] = targetArray[3];
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                if (DebugTextBox != null && DebugTextEnable) DebugTextBox.UpdateDebugWindow("Item Err:Item=" + PLCSymbol + ":" + ex.Message + ":" + ex.StackTrace);
            }
        }

        private void SetPrevValue(object value)
        {
            try
            {

                byte[] targetArray = null;
                switch (_datatype)
                {
                    case SHDataType.DataType.BOOL_TYPE:

                        byte targetValue = PrevByteArray[_byteAddress];
                        byte refValue = (byte)(1 << _bAddr);
                        if ((bool)value)
                        {
                            targetValue = (byte)(targetValue | refValue);
                        }
                        else
                        {
                            refValue = (byte)~refValue;
                            targetValue = (byte)(targetValue & refValue);
                        }
                        PrevByteArray[_byteAddress] = targetValue;

                        break;

                    case SHDataType.DataType.BYTE_TYPE:
                        PrevByteArray[_byteAddress] = (byte)value;
                        break;

                    case SHDataType.DataType.INT16_TYPE:

                        targetArray = BitConverter.GetBytes((short)value);

                        break;

                    case SHDataType.DataType.INT32_TYPE:
                        targetArray = BitConverter.GetBytes((int)value);

                        break;

                    case SHDataType.DataType.FLOAT_TYPE:
                        targetArray = BitConverter.GetBytes((float)value);

                        break;

                    case SHDataType.DataType.ASCII_TYPE:
                        string targetString = (string)value;
                        if (targetString.Length > ASCIILength)
                            targetString = targetString.Substring(0, ASCIILength);
                        else if (targetString.Length < ASCIILength)
                        {
                            targetString = targetString.PadRight(ASCIILength - targetString.Length);
                        }
                        targetArray = ASCIIEncoding.ASCII.GetBytes(targetString);
                        Array.Copy(targetArray, 0, PrevByteArray, _byteAddress, targetArray.Length);
                        targetArray = null;
                        break;

                }

                if (targetArray != null)
                {
                    if (ByteSwap)
                    {
                        PrevByteArray[_byteAddress + 1] = targetArray[0];
                        PrevByteArray[_byteAddress] = targetArray[1];
                        if (targetArray.Length == 4)
                        {
                            PrevByteArray[_byteAddress + 3] = targetArray[2];
                            PrevByteArray[_byteAddress + 2] = targetArray[3];
                        }
                    }
                    else
                    {
                        PrevByteArray[_byteAddress] = targetArray[0];
                        PrevByteArray[_byteAddress + 1] = targetArray[1];
                        if (targetArray.Length == 4)
                        {
                            PrevByteArray[_byteAddress + 2] = targetArray[2];
                            PrevByteArray[_byteAddress + 3] = targetArray[3];
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                if (DebugTextBox != null && DebugTextEnable) DebugTextBox.UpdateDebugWindow("Item Err:Item=" + PLCSymbol + ":" + ex.Message + ":" + ex.StackTrace);
            }
        }

        public int ByteAddress
        {
            get { return _byteAddress; }
            set
            {
                if (value < 0)
                {
                    _byteAddress = 0;
                }
                else
                {
                    _byteAddress = value;
                }
            }
        }
        public int BitAddress
        {
            get { return _bAddr; }
            set
            {
                if (value > 7)
                    _bAddr = 7;
                else if (value < 0)
                    _bAddr = -1;
                else
                    _bAddr = value;
            }
        }
    }
}
