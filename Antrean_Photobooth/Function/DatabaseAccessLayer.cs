using System.Data;
using System.Data.SqlClient;
using Antrean_Photobooth.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Antrean_Photobooth.Function
{
    public class DatabaseAccessLayer
    {
        // Diisi dari konfigurasi "ConnectionStrings:DefaultConnection" di Program.cs
        public static string DefaultConnectionString { get; set; } = "";

        public string ConnectionString => DefaultConnectionString;

    }


}
