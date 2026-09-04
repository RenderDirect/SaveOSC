using Microsoft.Data.Sqlite;
using System;

namespace SQLite_Connection{

    public class SQLite_Integration : IDisposable 
    {
        private SqliteConnection dbConnection;
        private SqliteCommand cachedInsertCommand;
        private SqliteParameter passed_Address;
        private SqliteParameter passed_Value;
        private SqliteCommand cachedSelectCommand;
        private SqliteCommand cachedClearCommand;


        private void InitializePreview()
        {
            //Creates table within volatile memory (:memory:)
            dbConnection = new SqliteConnection("Data Source=SaveOSC_Preview; Mode = Memory; Cache = Shared");
            dbConnection.Open();

            // Creates Table for Current Avatar Parameter Preview
            using var command = dbConnection.CreateCommand();
            command.CommandText =
                "CREATE TABLE IF NOT EXISTS OscSavePreview (Address TEXT PRIMARY KEY, Value TEXT)";
            command.ExecuteNonQuery();

            cached_OscToSQL_PassData();
            cached_ReadTable();
            cached_ClearDB();
        }

        public void Dispose()
        {
            cachedInsertCommand?.Dispose();
            cachedSelectCommand?.Dispose();
            cachedClearCommand?.Dispose();
            dbConnection.Close();
            dbConnection.Dispose();
        }


        private void cached_ReadTable()
        {
            //Init Command
            cachedSelectCommand = dbConnection.CreateCommand();
            cachedSelectCommand.CommandText = "SELECT Address, Value FROM OscSavePreview";
        }
        private void ReadTable()
        {
            //loops though DB to write addresses and values into terminal 
            using (var reader = cachedSelectCommand.ExecuteReader())
            {
                Console.Clear();
                //Runs before loop to clear prior elements from console that are not in DB anymore.
                while (reader.Read())
                {

                    string address = reader.GetString(0);
                    string val = reader.GetString(1);

                    Console.WriteLine($"Address: {address}, Value: {val}");
                }
            }
        }
    

        private void cached_OscToSQL_PassData()
        {
            /*
            * Pass data to OscSavePreview Table (Address,Value)
            * If Address is the same, it'll keep current Address and update Value to its new state
            * Address and Value received from OscToSQL_PassData()
            * Command cached during InitializePreview()
           */
            cachedInsertCommand = dbConnection.CreateCommand();
            cachedInsertCommand.CommandText = @"
                INSERT INTO OscSavePreview (Address, Value)
                VALUES ($Address, $Value)
                ON CONFLICT (Address) DO UPDATE SET VALUE = excluded.Value";
            passed_Address = cachedInsertCommand.Parameters.Add("$Address", SqliteType.Text);
            passed_Value = cachedInsertCommand.Parameters.Add("$Value", SqliteType.Integer);
        }
        public void OscToSQL_PassData(string addAddress, object addValue)
        {
            //Passes data through cachedInsertCommand and executes
            passed_Address.Value = addAddress;
            passed_Value.Value = addValue;

            cachedInsertCommand.ExecuteNonQuery();
            ReadTable();
        }


        private void cached_ClearDB()
        {
            //Clears Preview Database
            cachedClearCommand = dbConnection.CreateCommand();
            cachedClearCommand.CommandText = @"
            DELETE FROM OscSavePreview";
        }
        public void ClearDB()
        {
            cachedClearCommand.ExecuteNonQuery();
        }
    

    public SQLite_Integration()
        {
            InitializePreview();
        }
    }
}