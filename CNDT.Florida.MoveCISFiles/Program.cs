using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;

namespace CNDT.Florida.MoveCISFiles
{
    internal class Program
    {
        static string mConnString = ConfigurationManager.AppSettings.Get("DBConnection");
        static string basePath = ConfigurationManager.AppSettings.Get("AssetPath");
       
        static void Main(string[] args)
        {
            Process();
        }
        public static DataTable GetJobFileOptionDetails()
        {
             string GetDashboard = ConfigurationManager.AppSettings.Get("GetDashboard");
            DataTable dt = new DataTable();

            using (SqlConnection con = new SqlConnection(mConnString))
            {
                using (SqlCommand cmd = new SqlCommand(
                    GetDashboard, con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }
        public static void UpdateSplitFileToPrint(string jobOptionId)
        {
            string UpdateSplitfiletoPrint = ConfigurationManager.AppSettings.Get("UpdateSplitfiletoPrint");
            using (SqlConnection con = new SqlConnection(mConnString))
            {
                using (SqlCommand cmd = new SqlCommand(
                    UpdateSplitfiletoPrint, con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add(
                        "@Joboptionid",
                        SqlDbType.VarChar,
                        100
                    ).Value = jobOptionId;

                    con.Open();

                    cmd.ExecuteNonQuery();
                }
            }
        }
        public static void Process()
        {
            try
            {
                string msg = "start";
                Log("Process -" + msg);
                DataTable dt1 = new DataTable();


                dt1 = GetJobFileOptionDetails();

                foreach (DataRow row in dt1.Rows)
                {
                    try
                    {
                        // Values coming from DataTable
                        string fileId = Convert.ToString(row[0]);
                        string jobId = Convert.ToString(row[1]);
                        string optionId = Convert.ToString(row[2]);

                        if (string.IsNullOrWhiteSpace(fileId) ||
                            string.IsNullOrWhiteSpace(jobId) ||
                            string.IsNullOrWhiteSpace(optionId))
                        {
                            continue;
                        }
                        Log("Process -" + fileId);
                        /*
                         Source structure:

                         Dashboard_Files
                             \FileId
                                \JobId
                                   \OptionId
                                      \proof.pdf
                        */

                        string sourceFile = Path.Combine(
                            basePath,
                            "Dashboard_Files",
                            fileId,
                            jobId,
                            optionId, "Proof_Files",
                            "proof.pdf");

                        /*
                         Destination:

                         \\...\99999\3\2\3_2.pdf
                        */

                        string newFileName =
                            jobId + "_" + optionId + ".pdf";

                        string destinationFile = Path.Combine(
                            basePath,
                            "Dashboard_Files",
                            fileId,
                            jobId,
                            optionId,
                            newFileName);

                        // Check proof.pdf exists
                        if (!System.IO.File.Exists(sourceFile))
                        {
                            Console.WriteLine(
                                "proof.pdf not found: " + sourceFile);

                            continue;
                        }

                        // If destination PDF already exists
                        if (System.IO.File.Exists(destinationFile))
                        {
                            System.IO.File.Delete(destinationFile);
                        }

                        // Move + Rename
                        System.IO.File.Copy(sourceFile, destinationFile);
                        UpdateSplitFileToPrint(optionId);
                        Console.WriteLine(
                            "Moved successfully: " + destinationFile);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(
                            "Error: " + ex.Message);
                    }
                   
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Log("Error -" + ex.Message);
            }
        }

        public static void Log(string value)
        {
            string folderPath = ConfigurationManager.AppSettings.Get("Logpath");

            // Create folder if it doesn't exist
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // Add filename
            string filePath = Path.Combine(folderPath, "Log_JobdetailMOVEFile_{DateTime.Now:yyyyMMdd_HHmmss}.txt");

            System.IO.File.AppendAllText(
                filePath,
                value + Environment.NewLine
            );
        }
    }
}
