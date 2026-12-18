using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

static class ActivityTest
{
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_open(byte[] path, out IntPtr db);
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_exec(IntPtr db, byte[] query, IntPtr callback, IntPtr data, IntPtr error);
    [DllImport("winsqlite3.dll")]
    static extern int sqlite3_close(IntPtr db);
    static byte[] Utf(string s)
    {
        return Encoding.UTF8.GetBytes(s + "\0");
    }

    static void Main()
    {
        string temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string profile = Path.Combine(temp, "pet-name.txt");
        try
        {
            if (PetSettings.ReadName(temp) != null) throw new Exception("Missing name should use the default");
            File.WriteAllText(profile, "  星云 Luna \r\n", Encoding.UTF8);
            if (PetSettings.ReadName(temp) != "星云 Luna") throw new Exception("Name override failed");
            File.WriteAllText(profile, "A\nB");
            if (PetSettings.ReadName(temp) != null) throw new Exception("Invalid name was accepted");
        }
        finally
        {
            File.Delete(profile);
            Directory.Delete(temp);
        }
        string file = Path.GetTempFileName();
        IntPtr db = IntPtr.Zero;
        try
        {
            if (sqlite3_open(Utf(file), out db) != 0)
                throw new IOException("Cannot create test database");
            Action<string, int> check = delegate (string sql, int expected)
            {
                if (sqlite3_exec(db, Utf(sql), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero) != 0)
                    throw new Exception("Could not prepare test data");
                int actual = Activity.Count(file);
                if (actual != expected)
                    throw new Exception("Expected " + expected + ", got " + actual);
            };
            check(@"CREATE TABLE thread_turns(thread_id,rollout_ordinal,status,started_at,completed_at);
                INSERT INTO thread_turns VALUES ('orphan',1,'inProgress',CAST(strftime('%s','now') AS INTEGER),NULL),
                ('orphan',2,'completed',CAST(strftime('%s','now') AS INTEGER),CAST(strftime('%s','now') AS INTEGER)),('old',1,'inProgress',1,NULL);", 0);
            check("INSERT INTO thread_turns VALUES ('a',1,'inProgress',CAST(strftime('%s','now') AS INTEGER),NULL),('b',1,'inProgress',CAST(strftime('%s','now') AS INTEGER),NULL);", 2);
            check("UPDATE thread_turns SET status='completed',completed_at=CAST(strftime('%s','now') AS INTEGER) WHERE thread_id='a';", 1);
            check("UPDATE thread_turns SET status='interrupted' WHERE thread_id='b';", 0);
            check("INSERT INTO thread_turns VALUES ('a',2,'inProgress',CAST(strftime('%s','now') AS INTEGER),NULL);", 1);
            check("UPDATE thread_turns SET status='failed' WHERE thread_id='a';", 0);
            Console.WriteLine("PASS concurrent, completed, interrupted, failed and stale turns");
        }
        finally
        {
            if (db != IntPtr.Zero)
                sqlite3_close(db);
            File.Delete(file);
        }
    }
}
