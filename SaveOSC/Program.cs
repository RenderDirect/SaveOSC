using System;
using System.Net;

namespace SaveOSC
{
    class Program
    {
        static void Main(string[] args)
        {
            OSC_Communication oscCommunication = new OSC_Communication();

            // Console.WriteLine($"Parsed - {oscCommunication.givenAddress}: {oscCommunication.givenValue}");
            Console.ReadLine();
        }
    }
}
