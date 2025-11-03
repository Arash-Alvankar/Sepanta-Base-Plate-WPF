using System;
using System.Windows;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using static Sepanta.BasePlate;

namespace Sepanta
{
    public class ColumnSection
    {
        public string Label { get; set; }
        public string Material { get; set; }
        public double H { get; set; }
        public double B { get; set; }
        public double Tf { get; set; }
        public double Tw { get; set; }
        public double Z2 { get; set; }
        public double Z3 { get; set; }
    }

    public class SteelProperties
    {
        public double Fy { get; set; }
        public double Fu { get; set; }
    }

    public class AccessReader
    {
        public static List<string> GetUnits(string accessFilePath)
        {
            var units = new List<string> { "", "" }; // [0]=forceUnit, [1]=lengthUnit

            try
            {
                using (var connection = new OleDbConnection(
                    $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accessFilePath};"))
                {
                    connection.Open();
                    string query = "SELECT [CurrUnits] FROM [Program Control]";

                    using (var cmd = new OleDbCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read() && reader["CurrUnits"] != DBNull.Value)
                        {
                            string[] parts = reader["CurrUnits"].ToString().Split(',');
                            if (parts.Length >= 2)
                            {
                                units[0] = parts[0].Trim(); // Force unit
                                units[1] = parts[1].Trim(); // Length unit
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error In Reading \"Program Control\" Table:\n" + ex.Message);
            }
            return units;
        }

        public static (string Name, double Height) GetLowestStory(string accessFilePath)
        {
            string lowestName = "";
            double lowestHeight = 0;

            try
            {
                using (var connection = new OleDbConnection(
                    $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accessFilePath};"))
                {
                    connection.Open();
                    string query = "SELECT [Name], [Height] FROM [Story Data]";

                    using (var cmd = new OleDbCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        var storyNames = new List<string>();
                        var storyHeights = new List<double>();

                        while (reader.Read())
                        {
                            string name = reader["Name"].ToString();
                            double height = Convert.ToDouble(reader["Height"]);
                            storyNames.Add(name);
                            storyHeights.Add(height);
                        }

                        if (storyNames.Count >= 2)
                        {
                            lowestName = storyNames[storyNames.Count - 2];
                            lowestHeight = storyHeights[storyHeights.Count - 2];
                        }
                        else if (storyNames.Count == 1)
                        {
                            lowestName = storyNames[0];
                            lowestHeight = storyHeights[0];
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error In Reading \"Story Data\" Table:\n" + ex.Message);
            }

            return (lowestName, lowestHeight);
        }

        public static Dictionary<string, int> GetColumns(string accessFilePath)
        {
            var columns = new Dictionary<string, int>();
            string lowestStory = GetLowestStory(accessFilePath).Name;
            try
            {
                using (var conn = new OleDbConnection($@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accessFilePath};"))
                {
                    conn.Open();
                    string query = "SELECT [Label], [UniqueName] FROM [Column Connectivity] WHERE [Story] = ?";
                    using (var cmd = new OleDbCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", lowestStory);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                if (reader["Label"] != DBNull.Value && reader["UniqueName"] != DBNull.Value)
                                {
                                    string label = reader["Label"].ToString();
                                    if (int.TryParse(reader["UniqueName"].ToString(), out int uniqueName))
                                    {
                                        columns[label] = uniqueName;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error In Reading \"Column Connectivity\" Table:\n" + ex.Message);
            }

            return columns;
        }

        public static string GetSectionName(string accessFilePath, int uniqueName)
        {
            string sectionName = "";
            string lowestStory = GetLowestStory(accessFilePath).Name;

            try
            {
                if (string.IsNullOrWhiteSpace(lowestStory))
                    return "";

                using (var conn = new OleDbConnection($@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accessFilePath};"))
                {
                    conn.Open();
                    string query = "SELECT [AnalysisSect] FROM [Frame Assignments - Sections] " +
                                   "WHERE [UniqueName] = ? AND [Story] = ?";
                    using (var cmd = new OleDbCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", uniqueName);
                        cmd.Parameters.AddWithValue("?", lowestStory);

                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                            sectionName = result.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error In Reading \"Frame Assignments - Sections\" Table:\n" + ex.Message);
            }
            return sectionName;
        }

        public static SteelProperties GetSteelProperties(string accessFilePath, string material)
        {
            var props = new SteelProperties();

            try
            {
                using (var conn = new OleDbConnection($@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accessFilePath};"))
                {
                    conn.Open();
                    string query = @"SELECT [Fy], [Fu] FROM [Material Properties - Steel] WHERE [Name] = ?";

                    using (var cmd = new OleDbCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", material);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                props.Fy = reader["Fy"] != DBNull.Value ? Convert.ToDouble(reader["Fy"]) : 0;
                                props.Fu = reader["Fu"] != DBNull.Value ? Convert.ToDouble(reader["Fu"]) : 0;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error In Reading \"Material Properties - Steel\" Table:\n" + ex.Message);
            }

            return props;
        }

        public static ColumnSection GetSectionProp(string accessFilePath, string sectionName)
        {
            ColumnSection section = null;

            try
            {
                using (var conn = new OleDbConnection(
                    $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accessFilePath};"))
                {
                    conn.Open();

                    string query = @"SELECT [Material], [t3], [t2], [tf], [tw] , [Z22], [Z33]
                             FROM [Frame Sections] 
                             WHERE [Name] = ?";

                    using (var cmd = new OleDbCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", sectionName);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                section = new ColumnSection
                                {
                                    Material = reader["Material"] != DBNull.Value ? Convert.ToString(reader["Material"]) : "",
                                    H = reader["t3"] != DBNull.Value ? Convert.ToDouble(reader["t3"]) : 0,
                                    B = reader["t2"] != DBNull.Value ? Convert.ToDouble(reader["t2"]) : 0,
                                    Tf = reader["tf"] != DBNull.Value ? Convert.ToDouble(reader["tf"]) : 0,
                                    Tw = reader["tw"] != DBNull.Value ? Convert.ToDouble(reader["tw"]) : 0,
                                    Z2 = reader["Z22"] != DBNull.Value ? Convert.ToDouble(reader["Z22"]) : 0,
                                    Z3 = reader["Z33"] != DBNull.Value ? Convert.ToDouble(reader["Z33"]) : 0
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error In Reading \"Frame Sections\" Table:\n" + ex.Message);
            }
            return section;
        }

        public static CalculationResult GetForces(string accessFilePath, string lowestStory, string uniqueName)
        {
            CalculationResult CR = new CalculationResult();

            try
            {
                string connString = $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={accessFilePath};Persist Security Info=False;";

                using (OleDbConnection conn = new OleDbConnection(connString))
                {
                    conn.Open();

                    string query = "SELECT P, V2, V3, M2, M3 FROM [Column Forces] WHERE Story = @story And UniqueName = @uniqueName AND Station = @Station";


                    using (OleDbCommand cmd = new OleDbCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@story", lowestStory);
                        cmd.Parameters.AddWithValue("@uniqueName", uniqueName);
                        cmd.Parameters.AddWithValue("@Station", 0);

                        using (OleDbDataAdapter da = new OleDbDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);

                            if (dt.Rows.Count > 0)
                            {
                                CR.P = Math.Abs(dt.AsEnumerable().Min(r => Convert.ToDouble(r["P"])));
                                CR.T = Math.Abs(dt.AsEnumerable().Max(r => Convert.ToDouble(r["P"])));

                                CR.V2p = dt.AsEnumerable().Max(r => Convert.ToDouble(r["V2"]));
                                CR.V2n = dt.AsEnumerable().Min(r => Convert.ToDouble(r["V2"]));

                                CR.V3p = dt.AsEnumerable().Max(r => Convert.ToDouble(r["V3"]));
                                CR.V3n = dt.AsEnumerable().Min(r => Convert.ToDouble(r["V3"]));

                                CR.M2p = dt.AsEnumerable().Max(r => Convert.ToDouble(r["M2"]));
                                CR.M2n = dt.AsEnumerable().Min(r => Convert.ToDouble(r["M2"]));

                                CR.M3p = dt.AsEnumerable().Max(r => Convert.ToDouble(r["M3"]));
                                CR.M3n = dt.AsEnumerable().Min(r => Convert.ToDouble(r["M3"]));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error reading 'Column Forces' table:\n" + ex.Message);
            }

            return CR;
        }
    }
}