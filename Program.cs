using System;
using SaveOSC.SQL_Integration;
using SaveOSC_Communication;

namespace SaveOSC
{

    class Program
    {

        static void Main(string[] args)
        {
            OSC_Communication MasterOscCommunicator = new OSC_Communication();

            Category CategoryTest1 = new Category("TestingTable", MasterOscCommunicator);
            PreviewWindow Previewtesting =new (MasterOscCommunicator);
            
            
            Console.ReadLine();

            CategoryTest1.Dispose();
            Previewtesting.Dispose();

        }
    }
}
