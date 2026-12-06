using System.Data;
using Antrean_Photobooth.Models;
using Microsoft.Data.SqlClient;

namespace Antrean_Photobooth.Data
{
    /// <summary>Akses SQL Server. Skema dan stored procedure ada di db/schema.sql.</summary>
    public class SqlQueueRepository : IQueueRepository
    {
        private readonly string _connectionString;

        public SqlQueueRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<QueueStatus> GetStatusAsync()
        {
            const string sql = @"
SELECT ISNULL((SELECT TOP 1 Queue FROM TBL_Queue WHERE Status = 1 ORDER BY ID DESC), 0),
       (SELECT COUNT(*) FROM TBL_Queue WHERE Status = 0);";

            await using var conn = await OpenAsync();
            await using var cmd = new SqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();
            return new QueueStatus(Convert.ToInt32(reader[0]), Convert.ToInt32(reader[1]));
        }

        public async Task<int> RegisterAsync(string name, string email, string phone, string paymentType)
        {
            await using var conn = await OpenAsync();
            await using var cmd = Procedure(conn, "sp_InsertAntrian");
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = (object)email ?? DBNull.Value;
            cmd.Parameters.Add("@No_Telp", SqlDbType.VarChar, 20).Value = phone;
            cmd.Parameters.Add("@PaymentType", SqlDbType.VarChar, 10).Value = paymentType;
            return Convert.ToInt32(await cmd.ExecuteScalarAsync() ?? 0);
        }

        public async Task<AdminStats> GetStatsAsync()
        {
            await using var conn = await OpenAsync();
            await using var cmd = Procedure(conn, "sp_GetAdminStats");
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return new AdminStats(0, 0, 0);
            return new AdminStats(
                Convert.ToInt32(reader["TotalDaftar"]),
                Convert.ToInt32(reader["SisaAntrian"]),
                Convert.ToInt32(reader["NomorSekarang"]));
        }

        public async Task<IReadOnlyList<QueueEntry>> GetListAsync()
        {
            var list = new List<QueueEntry>();
            await using var conn = await OpenAsync();
            await using var cmd = Procedure(conn, "sp_GetQueueList");
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new QueueEntry(
                    Convert.ToInt32(reader["ID"]),
                    Convert.ToInt32(reader["Queue"]),
                    Convert.ToString(reader["Name"]),
                    Convert.ToString(reader["No_Telp"]),
                    reader["PaymentType"] as string ?? "-",
                    (QueueState)Convert.ToInt32(reader["Status"]),
                    Convert.ToDateTime(reader["Date"])));
            }
            return list;
        }

        public async Task<CallResult> CallNextAsync()
        {
            await using var conn = await OpenAsync();
            await using var cmd = Procedure(conn, "sp_CallNext");
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync() || reader["Call_Queue"] == DBNull.Value) return null;

            Guest Read(string prefix) => new(
                Convert.ToInt32(reader[prefix + "_Queue"]),
                Convert.ToString(reader[prefix + "_Name"]),
                Convert.ToString(reader[prefix + "_Telp"]));

            var called = Read("Call");
            var next = reader["Prep_Queue"] == DBNull.Value ? null : Read("Prep");
            return new CallResult(called, next);
        }

        public async Task<int> UndoCallAsync()
        {
            await using var conn = await OpenAsync();
            await using var cmd = Procedure(conn, "sp_UndoCall");
            var result = await cmd.ExecuteScalarAsync();
            return result is null or DBNull ? 0 : Convert.ToInt32(result);
        }

        private async Task<SqlConnection> OpenAsync()
        {
            var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            return conn;
        }

        private static SqlCommand Procedure(SqlConnection conn, string name) =>
            new(name, conn) { CommandType = CommandType.StoredProcedure };
    }
}
