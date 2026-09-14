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
            CategoryTest1.parameters = [];


            PreviewWindow Previewtesting =new (MasterOscCommunicator);


            Category CategoryTest2 = new Category("SecondTable", MasterOscCommunicator);
            CategoryTest2.parameters = [];

            
            Console.ReadLine();

            CategoryTest1.Dispose();
            CategoryTest2.Dispose();
            Previewtesting.Dispose();

        }
    }
}
