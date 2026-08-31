using Rug.Osc;
using System.Threading;
using System.Linq;

public class OSC_Communication
{
    private OscReceiver saveOSC_Receiver;
    private Thread threadRun;

    //Blacklists unwanted values from being passthrough
    string[] blacklist = { "VF", "Velocity", "Angular", "Go/", "Grounded" };
    public string givenAddress;
    public object givenValue;

    public OSC_Communication()
    {
        StartOscListener();
    }

    private void StartOscListener()
    {
        saveOSC_Receiver = new OscReceiver(9001);
        saveOSC_Receiver.Connect();

        threadRun = new Thread(ListenLoop) { IsBackground = true };
        threadRun.Start();
    }

    private void ListenLoop()
    {
        while (saveOSC_Receiver.State == OscSocketState.Connected)
        {
            OscPacket packet = saveOSC_Receiver.Receive();

            if (packet is OscMessage message)
            {

                string address = message.Address;
                object value = message.Count > 0 ? message[0] : "No Value";


                if (!blacklist.Any(item => address.Contains(item)))
                {
                    givenAddress = address;
                    givenValue = value;
                    Console.WriteLine($"VRChat_OSC - {address}: {value}");
                }
            }
        }
    }
}