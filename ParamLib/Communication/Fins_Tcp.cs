using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ParamLib
{
    public class Fins_Tcp
    {
        int RcvTimeOut = 5000;
        Socket sockt_FinsUdp;
        string plcIpAddress;//PLC的IP地址
        int plcPort;//PLC的端口号
        string pcIpAddress;//PC的IP地址
        bool plcIsConnected = false;//PLC是否连接
        byte plcNode;//PLC节点地址
        byte pcNode;//PC节点地址

        byte[] receiveBytes = null;

        private static object thislock = new object();
        public Fins_Tcp(string plc_IpAddress, byte plc_node, int plc_Port, string pc_IpAddress, byte pc_node)
        {
            sockt_FinsUdp = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            this.plcIpAddress = plc_IpAddress;
            this.plcNode = plc_node;
            this.plcPort = plc_Port;
            this.pcIpAddress = pc_IpAddress;
            this.pcNode = pc_node;
        }
        /// <summary>
        /// 连接PLC
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public bool ConnectPlc(out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            try
            {

                sockt_FinsUdp.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout, RcvTimeOut);//接收数据5秒的超时
                EndPoint endPoint = new IPEndPoint(IPAddress.Parse(plcIpAddress), plcPort);
                sockt_FinsUdp.Connect(endPoint);

                receiveBytes = new byte[2048];
                result = SendShake(out errorMsg);
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            return result;
        }

        public bool DisConnectPlc(out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            try
            {
                sockt_FinsUdp.Disconnect(false);
                sockt_FinsUdp.Dispose();
                receiveBytes = new byte[2048];
                result = true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            return result;
        }

        private bool SendShake(out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            try
            {
                byte[] finsCmd = new byte[20];
                finsCmd[0] = 0x46;//ICF
                finsCmd[1] = 0x49;//RSV
                finsCmd[2] = 0x4e;//GCT
                finsCmd[3] = 0x53;//PLC网络地址

                finsCmd[4] = 0x00;//PLC节点地址
                finsCmd[5] = 0x00;//PLC单元地址
                finsCmd[6] = 0x00;//PC网络地址
                finsCmd[7] = 0x0c;//PC节点地址

                finsCmd[8] = 0x00;//PC单元地址
                finsCmd[9] = 0x00;//SID
                finsCmd[10] = 0x00;//命令码
                finsCmd[11] = 0x00;//命令码

                finsCmd[12] = 0x00;//PC单元地址
                finsCmd[13] = 0x00;//SID
                finsCmd[14] = 0x00;//命令码
                finsCmd[15] = 0x00;//命令码


                finsCmd[16] = 0x00;//PC单元地址
                finsCmd[17] = 0x00;//SID
                finsCmd[18] = 0x00;//命令码
                finsCmd[19] = pcNode;//命令码

                result = SendData(finsCmd, out errorMsg);
                if (result)
                {
                    result = false;
                    int receiveCount = 0;
                    result = ReceiveData(receiveBytes, out errorMsg, out receiveCount);
                    if (result)
                    {
                        result = false;
                        byte[] validBytes = receiveBytes.Take(receiveCount).ToArray();
                        if (validBytes.Length == 24 && validBytes[19] == pcNode && validBytes[23] == plcNode)
                        {
                            result = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            return result;
        }

        public List<byte> ReadList(UInt16 startAddress, UInt16 readLength, out bool isSuccess, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            List<byte> readResultList = new List<byte>();
            isSuccess = false;
            bool result = false;
            errorMsg = string.Empty;
            byte[] finsCmd = new byte[34];



            finsCmd[0] = 0x46;
            finsCmd[1] = 0x49;
            finsCmd[2] = 0x4e;
            finsCmd[3] = 0x53;

            finsCmd[4] = 0x00;
            finsCmd[5] = 0x00;
            finsCmd[6] = 0x00;
            finsCmd[7] = 0x1a;

            finsCmd[8] = 0x00;
            finsCmd[9] = 0x00;
            finsCmd[10] = 0x00;
            finsCmd[11] = 0x02;

            finsCmd[12] = 0x00;
            finsCmd[13] = 0x00;
            finsCmd[14] = 0x00;
            finsCmd[15] = 0x00;



            finsCmd[16] = 0x80;//ICF
            finsCmd[17] = 0x00;//RSV
            finsCmd[18] = 0x02;//GCT
            finsCmd[19] = 0x00;//PLC网络地址
            finsCmd[20] = plcNode;//PLC节点地址
            finsCmd[21] = 0x00;//PLC单元地址
            finsCmd[22] = 0x00;//PC网络地址
            finsCmd[23] = pcNode;//PC节点地址
            finsCmd[24] = 0x00;//PC单元地址
            finsCmd[25] = 0x00;//SID

            finsCmd[26] = 0x01;//命令码
            finsCmd[27] = 0x01;//命令码
            switch (memoryRegion)
            {
                case MemoryRegion.DM_Word:
                    finsCmd[28] = 0x82;//代表不同的内存区域
                    byte[] address = BitConverter.GetBytes(startAddress);
                    finsCmd[29] = address[1];//读取起始地址高字节
                    finsCmd[30] = address[0];//读取起始地址低字节
                    finsCmd[31] = 0x00;//和读取位有关的地址
                    break;
            }

            byte[] readLengthBytes = BitConverter.GetBytes(readLength);
            finsCmd[32] = readLengthBytes[1];//读取寄存器长度的高字节
            finsCmd[33] = readLengthBytes[0];//读取寄存器长度的低字节

            try
            {
                result = SendData(finsCmd, out errorMsg);
                if (result)
                {
                    int receiveCount = 0;
                    result = ReceiveData(receiveBytes, out errorMsg, out receiveCount);
                    if (result)
                    {
                        byte[] validBytes = receiveBytes.Take(receiveCount).ToArray();
                        if (validBytes.Length == 30 + 2 * readLength && validBytes[28] == 0x00 && validBytes[29] == 0x00)
                        {
                            readResultList = validBytes.ToList().GetRange(30, 2 * readLength);
                            isSuccess = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            return readResultList;
        }


        public Int16 ReadInt16(UInt16 startAddress, out bool isSuccess, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                Int16 readResult = 0;
                isSuccess = false;
                bool result = false;
                errorMsg = string.Empty;
                List<byte> readBytes = ReadList(startAddress, 1, out result, out errorMsg);
                if (result)
                {
                    readResult = BitConverter.ToInt16(new byte[] { readBytes[1], readBytes[0] }, 0);
                    isSuccess = true;
                }
                return readResult;
            }
        }

        public UInt16 ReadUInt16(UInt16 startAddress, out bool isSuccess, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                UInt16 readResult = 0;
                isSuccess = false;
                bool result = false;
                errorMsg = string.Empty;
                List<byte> readBytes = ReadList(startAddress, 1, out result, out errorMsg);
                if (result)
                {
                    readResult = BitConverter.ToUInt16(new byte[] { readBytes[1], readBytes[0] }, 0);
                    isSuccess = true;
                }
                return readResult;
            }
        }

        public float ReadFloat32(UInt16 startAddress, out bool isSuccess, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                float readResult = 0;
                isSuccess = false;
                bool result = false;
                errorMsg = string.Empty;
                List<byte> readBytes = ReadList(startAddress, 2, out result, out errorMsg);
                if (result)
                {
                    readResult = BitConverter.ToSingle(new byte[] { readBytes[1], readBytes[0], readBytes[3], readBytes[2] }, 0);
                    isSuccess = true;
                }
                return readResult;
            }
        }


        public List<Int16> ReadInt16_List(UInt16 startAddress, UInt16 readLength, out bool isSuccess, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                List<Int16> dataList = new List<Int16>();
                isSuccess = false;
                bool result = false;
                errorMsg = string.Empty;
                List<byte> readBytes = ReadList(startAddress, readLength, out result, out errorMsg);
                if (result)
                {
                    for (int i = 0; i < readBytes.Count; i = i + 2)
                    {
                        Int16 readResult = BitConverter.ToInt16(new byte[] { readBytes[i + 1], readBytes[i] }, 0);
                        dataList.Add(readResult);
                    }
                    isSuccess = true;
                }
                return dataList;
            }
        }


        public List<UInt16> ReadUInt16_List(UInt16 startAddress, UInt16 readLength, out bool isSuccess, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                List<UInt16> dataList = new List<UInt16>();
                isSuccess = false;
                bool result = false;
                errorMsg = string.Empty;
                List<byte> readBytes = ReadList(startAddress, readLength, out result, out errorMsg);
                if (result)
                {
                    for (int i = 0; i < readBytes.Count; i = i + 2)
                    {
                        UInt16 readResult = BitConverter.ToUInt16(new byte[] { readBytes[i + 1], readBytes[i] }, 0);
                        dataList.Add(readResult);
                    }
                    isSuccess = true;
                }
                return dataList;
            }
        }


        public List<float> ReadFloat32_List(UInt16 startAddress, UInt16 readLength, out bool isSuccess, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                List<float> dataList = new List<float>();
                isSuccess = false;
                bool result = false;
                errorMsg = string.Empty;
                List<byte> readBytes = ReadList(startAddress, (ushort)(readLength * 2), out result, out errorMsg);
                if (result)
                {
                    for (int i = 0; i < readBytes.Count; i = i + 4)
                    {
                        float readResult = BitConverter.ToSingle(new byte[] { readBytes[i + 1], readBytes[i], readBytes[i + 3], readBytes[i + 2] }, 0);
                        dataList.Add(readResult);
                    }
                    isSuccess = true;
                }
                return dataList;
            }
        }


        public bool WriteList(UInt16 startAddress, byte[] writeValue, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {

            List<byte> readResultList = new List<byte>();
            bool isSuccess = false;
            bool result = false;
            errorMsg = string.Empty;
            byte[] finsCmd = new byte[34];


            finsCmd[0] = 0x46;
            finsCmd[1] = 0x49;
            finsCmd[2] = 0x4e;
            finsCmd[3] = 0x53;

            uint byteLength = (uint)(26 + writeValue.Length);
            byte[] byteLengthBytes = BitConverter.GetBytes(byteLength);
            finsCmd[4] = byteLengthBytes[3];
            finsCmd[5] = byteLengthBytes[2];//后面跟的字节长度
            finsCmd[6] = byteLengthBytes[1];
            finsCmd[7] = byteLengthBytes[0];

            finsCmd[8] = 0x00;
            finsCmd[9] = 0x00;
            finsCmd[10] = 0x00;
            finsCmd[11] = 0x02;

            finsCmd[12] = 0x00;
            finsCmd[13] = 0x00;
            finsCmd[14] = 0x00;
            finsCmd[15] = 0x00;

            finsCmd[16] = 0x80;//ICF
            finsCmd[17] = 0x00;//RSV
            finsCmd[18] = 0x02;//GCT
            finsCmd[19] = 0x00;//PLC网络地址
            finsCmd[20] = plcNode;//PLC节点地址
            finsCmd[21] = 0x00;//PLC单元地址
            finsCmd[22] = 0x00;//PC网络地址
            finsCmd[23] = pcNode;//PC节点地址
            finsCmd[24] = 0x00;//PC单元地址
            finsCmd[25] = 0x00;//SID

            finsCmd[26] = 0x01;//命令码
            finsCmd[27] = 0x02;//命令码
            switch (memoryRegion)
            {
                case MemoryRegion.DM_Word:
                    finsCmd[28] = 0x82;//代表不同的内存区域
                    byte[] address = BitConverter.GetBytes(startAddress);
                    finsCmd[29] = address[1];//读取起始地址高字节
                    finsCmd[30] = address[0];//读取起始地址低字节
                    finsCmd[31] = 0x00;//和读取位有关的地址
                    break;
            }

            ushort writeLength = (ushort)(writeValue.Length / 2);
            byte[] readLengthBytes = BitConverter.GetBytes(writeLength);
            finsCmd[32] = readLengthBytes[1];//写入寄存器长度的高字节
            finsCmd[33] = readLengthBytes[0];//写入寄存器长度的低字节
            List<byte> writeCmdList = new List<byte>();
            writeCmdList.AddRange(finsCmd);
            writeCmdList.AddRange(writeValue);
            try
            {
                result = SendData(writeCmdList.ToArray(), out errorMsg);
                if (result)
                {
                    int receiveCount = 0;
                    result = ReceiveData(receiveBytes, out errorMsg, out receiveCount);
                    if (result)
                    {
                        byte[] validBytes = receiveBytes.Take(receiveCount).ToArray();
                        if (validBytes.Length == 30 && validBytes[28] == 0x00 && validBytes[29] == 0x00)
                        {
                            isSuccess = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            return isSuccess;
        }


        public bool WriteInt16(UInt16 startAddress, Int16 value, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                bool result = false;
                errorMsg = string.Empty;
                byte[] tempWriteBytes = BitConverter.GetBytes(value);
                byte[] writeBytes = new byte[2];
                writeBytes[0] = tempWriteBytes[1];
                writeBytes[1] = tempWriteBytes[0];
                result = WriteList(startAddress, writeBytes, out errorMsg);
                return result;
            }
        }
        public bool WriteUInt16(UInt16 startAddress, UInt16 value, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                bool result = false;
                errorMsg = string.Empty;
                byte[] tempWriteBytes = BitConverter.GetBytes(value);
                byte[] writeBytes = new byte[2];
                writeBytes[0] = tempWriteBytes[1];
                writeBytes[1] = tempWriteBytes[0];
                result = WriteList(startAddress, writeBytes, out errorMsg);
                return result;
            }
        }

        public bool WriteFloat32(UInt16 startAddress, float value, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                bool result = false;
                errorMsg = string.Empty;
                byte[] tempWriteBytes = BitConverter.GetBytes(value);
                byte[] writeBytes = new byte[4];
                writeBytes[0] = tempWriteBytes[1];
                writeBytes[1] = tempWriteBytes[0];
                writeBytes[2] = tempWriteBytes[3];
                writeBytes[3] = tempWriteBytes[2];
                result = WriteList(startAddress, writeBytes, out errorMsg);
                return result;
            }
        }

        public bool WriteInt16_List(UInt16 startAddress, List<Int16> value, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {


                bool result = false;
                errorMsg = string.Empty;
                List<byte> byteList = new List<byte>();
                for (int i = 0; i < value.Count; i++)
                {
                    byte[] tempWriteBytes = BitConverter.GetBytes(value[i]);
                    byte[] writeBytes = new byte[2];
                    writeBytes[0] = tempWriteBytes[1];
                    writeBytes[1] = tempWriteBytes[0];
                    byteList.AddRange(writeBytes);
                }
                result = WriteList(startAddress, byteList.ToArray(), out errorMsg);
                return result;
            }
        }

        public bool WriteUInt16_List(UInt16 startAddress, List<UInt16> value, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                bool result = false;
                errorMsg = string.Empty;
                List<byte> byteList = new List<byte>();
                for (int i = 0; i < value.Count; i++)
                {
                    byte[] tempWriteBytes = BitConverter.GetBytes(value[i]);
                    byte[] writeBytes = new byte[2];
                    writeBytes[0] = tempWriteBytes[1];
                    writeBytes[1] = tempWriteBytes[0];
                    byteList.AddRange(writeBytes);
                }
                result = WriteList(startAddress, byteList.ToArray(), out errorMsg);
                return result;
            }
        }

        public bool WriteFloat32_List(UInt16 startAddress, List<float> value, out String errorMsg, MemoryRegion memoryRegion = MemoryRegion.DM_Word)
        {
            lock (thislock)
            {
                bool result = false;
                errorMsg = string.Empty;
                List<byte> byteList = new List<byte>();
                for (int i = 0; i < value.Count; i++)
                {
                    byte[] tempWriteBytes = BitConverter.GetBytes(value[i]);
                    byte[] writeBytes = new byte[4];
                    writeBytes[0] = tempWriteBytes[1];
                    writeBytes[1] = tempWriteBytes[0];
                    writeBytes[2] = tempWriteBytes[3];
                    writeBytes[3] = tempWriteBytes[2];
                    byteList.AddRange(writeBytes);
                }
                result = WriteList(startAddress, byteList.ToArray(), out errorMsg);
                return result;
            }
        }

        private bool SendData(byte[] bytes, out string errorMsg)
        {
            errorMsg = string.Empty;
            bool result = false;
            try
            {
                int sendCount = sockt_FinsUdp.Send(bytes, bytes.Length, SocketFlags.None);
                if (sendCount != bytes.Length)
                {
                    errorMsg = "实际发送出的字节数和需要发送的字节数不相等";
                    result = false;
                }
                result = true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            return result;
        }
        /// <summary>
        /// 对接收到的数据进行校验判断是否正确
        /// </summary>
        /// <param name="validBytes"></param>
        /// <param name="memoryRegion"></param>
        private void IsReceiveBytesSuccess(byte[] validBytes, MemoryRegion memoryRegion)
        {
            switch (memoryRegion)
            {
                case MemoryRegion.DM_Word:

                    break;
            }
        }

        private bool ReceiveData(byte[] receiveBytes, out string errorMsg, out int receiveCount)
        {
            receiveCount = 0;
            errorMsg = string.Empty;
            bool result = false;
            try
            {
                receiveCount = sockt_FinsUdp.Receive(receiveBytes);
                result = true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            return result;
        }






    }


    public enum MemoryRegion
    {
        DM_Word
    }
}
