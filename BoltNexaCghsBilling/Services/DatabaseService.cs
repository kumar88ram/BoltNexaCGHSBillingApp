using System.IO;
using Dapper;
using Microsoft.Data.Sqlite;
using BoltNexaCghsBilling.Models;

namespace BoltNexaCghsBilling.Services;

public class DatabaseService
{
    private readonly string _connectionString;

    public DatabaseService()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string dbPath = Path.Combine(baseDir, "cghs_master.db");
        
        // Fallback for development if file not in output dir yet
        if (!File.Exists(dbPath))
        {
            string parentDb = Path.Combine(baseDir, "..", "..", "..", "cghs_master.db");
            if (File.Exists(parentDb))
            {
                File.Copy(parentDb, dbPath, true);
            }
        }

        _connectionString = $"Data Source={dbPath}";
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        // Ensure tables exist
        conn.Execute(@"
            CREATE TABLE IF NOT EXISTS items (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                cghs_code TEXT UNIQUE NOT NULL,
                procedure_name TEXT NOT NULL,
                speciality TEXT NOT NULL,
                s_no INTEGER
            );

            CREATE TABLE IF NOT EXISTS rates (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                cghs_code TEXT NOT NULL,
                tier TEXT NOT NULL,
                facility_type TEXT NOT NULL,
                ward_type TEXT NOT NULL,
                rate REAL NOT NULL,
                UNIQUE(cghs_code, tier, facility_type, ward_type)
            );

            CREATE TABLE IF NOT EXISTS patients (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                beneficiary_id TEXT,
                card_no TEXT,
                patient_name TEXT NOT NULL,
                age INTEGER,
                gender TEXT,
                mobile TEXT,
                doctor_name TEXT,
                created_at DATETIME DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS bills (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                bill_no TEXT UNIQUE NOT NULL,
                bill_date DATETIME DEFAULT CURRENT_TIMESTAMP,
                patient_name TEXT NOT NULL,
                beneficiary_id TEXT,
                card_no TEXT,
                mobile TEXT,
                age INTEGER,
                gender TEXT,
                doctor_name TEXT,
                facility_type TEXT NOT NULL,
                tier TEXT NOT NULL,
                ward_type TEXT NOT NULL,
                total_amount REAL NOT NULL,
                discount REAL DEFAULT 0,
                net_amount REAL NOT NULL,
                payment_mode TEXT DEFAULT 'Cash',
                remarks TEXT
            );

            CREATE TABLE IF NOT EXISTS bill_items (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                bill_id INTEGER NOT NULL,
                cghs_code TEXT NOT NULL,
                procedure_name TEXT NOT NULL,
                speciality TEXT,
                unit_rate REAL NOT NULL,
                quantity INTEGER NOT NULL,
                total_amount REAL NOT NULL,
                FOREIGN KEY(bill_id) REFERENCES bills(id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS settings (
                key TEXT PRIMARY KEY,
                value TEXT
            );
        ");
    }

    public List<CghsItem> SearchItems(string query, string tier, string facility, string ward, int limit = 50)
    {
        using var conn = new SqliteConnection(_connectionString);
        string sql = @"
            SELECT i.id, i.cghs_code AS CghsCode, i.procedure_name AS ProcedureName, 
                   i.speciality AS Speciality, i.s_no AS SNo,
                   COALESCE(r.rate, 0) AS Rate
            FROM items i
            LEFT JOIN rates r ON i.cghs_code = r.cghs_code 
                             AND r.tier = @tier 
                             AND r.facility_type = @facility 
                             AND r.ward_type = @ward
            WHERE i.cghs_code LIKE @q OR i.procedure_name LIKE @q OR i.speciality LIKE @q
            ORDER BY 
                CASE WHEN i.cghs_code LIKE @exactQ THEN 1
                     WHEN i.procedure_name LIKE @exactQ THEN 2
                     ELSE 3 END,
                i.s_no ASC
            LIMIT @limit";

        return conn.Query<CghsItem>(sql, new { 
            q = $"%{query}%", 
            exactQ = $"{query}%",
            tier, 
            facility, 
            ward, 
            limit 
        }).AsList();
    }

    public decimal GetRate(string cghsCode, string tier, string facility, string ward)
    {
        using var conn = new SqliteConnection(_connectionString);
        string sql = @"
            SELECT COALESCE(rate, 0) 
            FROM rates 
            WHERE cghs_code = @cghsCode 
              AND tier = @tier 
              AND facility_type = @facility 
              AND ward_type = @ward";

        return conn.ExecuteScalar<decimal>(sql, new { cghsCode, tier, facility, ward });
    }

    public string GenerateNextBillNo()
    {
        using var conn = new SqliteConnection(_connectionString);
        int currentYear = DateTime.Now.Year;
        string prefix = $"BN-CGHS-{currentYear}-";
        
        string sql = "SELECT COUNT(*) FROM bills WHERE bill_no LIKE @pfx";
        int count = conn.ExecuteScalar<int>(sql, new { pfx = $"{prefix}%" });
        return $"{prefix}{(count + 1):D4}";
    }

    public bool SaveBill(Bill bill)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var trans = conn.BeginTransaction();

        try
        {
            if (string.IsNullOrWhiteSpace(bill.BillNo))
            {
                bill.BillNo = GenerateNextBillNo();
            }

            string billSql = @"
                INSERT INTO bills (
                    bill_no, bill_date, patient_name, beneficiary_id, card_no, mobile,
                    age, gender, doctor_name, facility_type, tier, ward_type,
                    total_amount, discount, net_amount, payment_mode, remarks
                ) VALUES (
                    @BillNo, @BillDate, @PatientName, @BeneficiaryId, @CardNo, @Mobile,
                    @Age, @Gender, @DoctorName, @FacilityType, @Tier, @WardType,
                    @TotalAmount, @Discount, @NetAmount, @PaymentMode, @Remarks
                );
                SELECT last_insert_rowid();";

            int billId = conn.ExecuteScalar<int>(billSql, bill, trans);
            bill.Id = billId;

            string itemSql = @"
                INSERT INTO bill_items (
                    bill_id, cghs_code, procedure_name, speciality,
                    unit_rate, quantity, total_amount
                ) VALUES (
                    @BillId, @CghsCode, @ProcedureName, @Speciality,
                    @UnitRate, @Quantity, @TotalAmount
                );";

            foreach (var item in bill.Items)
            {
                item.BillId = billId;
                conn.Execute(itemSql, item, trans);
            }

            trans.Commit();
            return true;
        }
        catch
        {
            trans.Rollback();
            throw;
        }
    }

    public List<Bill> GetRecentBills(int limit = 50)
    {
        using var conn = new SqliteConnection(_connectionString);
        string sql = @"
            SELECT id, bill_no AS BillNo, bill_date AS BillDate, patient_name AS PatientName,
                   beneficiary_id AS BeneficiaryId, card_no AS CardNo, mobile AS Mobile,
                   facility_type AS FacilityType, tier AS Tier, ward_type AS WardType,
                   total_amount AS TotalAmount, discount AS Discount, net_amount AS NetAmount,
                   payment_mode AS PaymentMode
            FROM bills
            ORDER BY id DESC
            LIMIT @limit";

        return conn.Query<Bill>(sql, new { limit }).AsList();
    }

    public Bill? GetBillWithItems(int billId)
    {
        using var conn = new SqliteConnection(_connectionString);
        string billSql = @"
            SELECT id, bill_no AS BillNo, bill_date AS BillDate, patient_name AS PatientName,
                   beneficiary_id AS BeneficiaryId, card_no AS CardNo, mobile AS Mobile,
                   age AS Age, gender AS Gender, doctor_name AS DoctorName,
                   facility_type AS FacilityType, tier AS Tier, ward_type AS WardType,
                   total_amount AS TotalAmount, discount AS Discount, net_amount AS NetAmount,
                   payment_mode AS PaymentMode, remarks AS Remarks
            FROM bills WHERE id = @billId";

        var bill = conn.QueryFirstOrDefault<Bill>(billSql, new { billId });
        if (bill != null)
        {
            string itemsSql = @"
                SELECT id, bill_id AS BillId, cghs_code AS CghsCode, procedure_name AS ProcedureName,
                       speciality AS Speciality, unit_rate AS UnitRate, quantity AS Quantity,
                       total_amount AS TotalAmount
                FROM bill_items WHERE bill_id = @billId";

            var items = conn.Query<BillItem>(itemsSql, new { billId }).ToList();
            bill.Items = new System.Collections.ObjectModel.ObservableCollection<BillItem>(items);
        }
        return bill;
    }

    public Dictionary<string, string> GetSettings()
    {
        using var conn = new SqliteConnection(_connectionString);
        var rows = conn.Query<(string key, string value)>("SELECT key, value FROM settings");
        var dict = new Dictionary<string, string>();
        foreach (var r in rows)
        {
            dict[r.key] = r.value;
        }
        return dict;
    }

    public void SaveSetting(string key, string value)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Execute("INSERT OR REPLACE INTO settings (key, value) VALUES (@key, @value)", new { key, value });
    }
}
