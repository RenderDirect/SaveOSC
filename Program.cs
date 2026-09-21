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
            CategoryTest1.parameters.Add(new BlobHandles.BlobString("/avatar/parameters/VRCLT_Enabled"));
            CategoryTest1.parameters.Add(new BlobHandles.BlobString("/avatar/parameters/Emotion"));


            PreviewWindow Previewtesting =new (MasterOscCommunicator);


            Category CategoryTest2 = new Category("SecondTable", MasterOscCommunicator);
            CategoryTest2.parameters.Add(new BlobHandles.BlobString("/avatar/parameters/VF225_Clothes/Antistar/Tundra_Guard/Toggle_Coat"));
            CategoryTest2.parameters.Add(new BlobHandles.BlobString("/avatar/parameters/VF226_Clothes/Antistar/Tundra_Guard/Toggle_Shirt"));
            CategoryTest2.parameters.Add(new BlobHandles.BlobString("/avatar/parameters/VF227_Clothes/Antistar/Tundra_Guard/Toggle_Pants"));

            
            Console.ReadLine();

            CategoryTest1.Dispose();
            CategoryTest2.Dispose();
            Previewtesting.Dispose();

        }
    }
}
