import urllib.request
import ssl
import json
import sqlite3
import os
import sys

ctx = ssl.create_default_context()
ctx.check_hostname = False
ctx.verify_mode = ssl.CERT_NONE

combos = [
    # Tier I
    ("tier_i", "nabh", "general_ward"),
    ("tier_i", "non_nabh", "general_ward"),
    ("tier_i", "superspeciality", "general_ward"),
    ("tier_i", "nabh", "semi_private_ward"),
    ("tier_i", "non_nabh", "semi_private_ward"),
    ("tier_i", "superspeciality", "semi_private_ward"),
    ("tier_i", "nabh", "private_ward"),
    ("tier_i", "non_nabh", "private_ward"),
    ("tier_i", "superspeciality", "private_ward"),
    # Tier II
    ("tier_ii", "nabh", "general_ward"),
    ("tier_ii", "non_nabh", "general_ward"),
    ("tier_ii", "nabh", "semi_private_ward"),
    ("tier_ii", "non_nabh", "semi_private_ward"),
    ("tier_ii", "nabh", "private_ward"),
    ("tier_ii", "non_nabh", "private_ward"),
    # Tier III
    ("tier_iii", "nabh", "general_ward"),
    ("tier_iii", "non_nabh", "general_ward"),
    ("tier_iii", "nabh", "semi_private_ward"),
    ("tier_iii", "non_nabh", "semi_private_ward"),
    ("tier_iii", "nabh", "private_ward"),
    ("tier_iii", "non_nabh", "private_ward"),
]

db_path = "cghs_master.db"
if os.path.exists(db_path):
    os.remove(db_path)

conn = sqlite3.connect(db_path)
cur = conn.cursor()

# Create Tables
cur.execute("""
CREATE TABLE IF NOT EXISTS items (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    cghs_code TEXT UNIQUE NOT NULL,
    procedure_name TEXT NOT NULL,
    speciality TEXT NOT NULL,
    s_no INTEGER
)
""")

cur.execute("""
CREATE TABLE IF NOT EXISTS rates (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    cghs_code TEXT NOT NULL,
    tier TEXT NOT NULL,
    facility_type TEXT NOT NULL,
    ward_type TEXT NOT NULL,
    rate REAL NOT NULL,
    UNIQUE(cghs_code, tier, facility_type, ward_type)
)
""")

cur.execute("""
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
)
""")

cur.execute("""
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
)
""")

cur.execute("""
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
)
""")

cur.execute("""
CREATE TABLE IF NOT EXISTS settings (
    key TEXT PRIMARY KEY,
    value TEXT
)
""")

# Insert initial settings
default_settings = [
    ("hospital_name", "BOLTNEXA HEALTHCARE CENTRE"),
    ("hospital_address", "Empanelled Under CGHS, Delhi NCR"),
    ("cghs_code", "CGHS/DEL/2026/089"),
    ("contact_number", "+91 98765 43210"),
    ("default_facility", "nabh"),
    ("default_tier", "tier_i"),
    ("default_ward", "general_ward"),
    ("receipt_footer", "Thank you for visiting BoltNexa Healthcare. Computer generated bill under CGHS guidelines.")
]
cur.executemany("INSERT OR REPLACE INTO settings (key, value) VALUES (?, ?)", default_settings)

cur.execute("CREATE INDEX IF NOT EXISTS idx_items_code ON items(cghs_code)")
cur.execute("CREATE INDEX IF NOT EXISTS idx_items_name ON items(procedure_name)")
cur.execute("CREATE INDEX IF NOT EXISTS idx_rates_lookup ON rates(cghs_code, tier, facility_type, ward_type)")

print("Database structure created. Fetching rates from CGHS portal...")

items_inserted = set()

for tier, facility, ward in combos:
    input_col = f"{tier}_{facility}_{ward}"
    url = f"https://cghs.mohfw.gov.in/AHIMSG5/hislogin/getCghsRateListLgnFtr?inputCol={input_col}"
    try:
        req = urllib.request.Request(url, headers={'User-Agent': 'Mozilla/5.0'})
        with urllib.request.urlopen(req, context=ctx, timeout=20) as resp:
            data = json.loads(resp.read().decode('utf-8'))
            rate_list = data.get('rateListArray', [])
            print(f"Fetched {len(rate_list)} items for {input_col}")

            rate_tuples = []
            for item in rate_list:
                code = item.get('alphanumeric_code', '').strip()
                name = item.get('cghs_treatment_procedure_investigation_list', '').strip()
                spec = item.get('speciality_classification', '').strip()
                s_no = int(item.get('s_no', 0)) if item.get('s_no', '').isdigit() else 0
                rate_str = item.get(input_col, '0').strip()
                try:
                    rate = float(rate_str)
                except ValueError:
                    rate = 0.0

                if code and code not in items_inserted:
                    cur.execute(
                        "INSERT OR IGNORE INTO items (cghs_code, procedure_name, speciality, s_no) VALUES (?, ?, ?, ?)",
                        (code, name, spec, s_no)
                    )
                    items_inserted.add(code)

                if code:
                    rate_tuples.append((code, tier, facility, ward, rate))

            cur.executemany(
                "INSERT OR REPLACE INTO rates (cghs_code, tier, facility_type, ward_type, rate) VALUES (?, ?, ?, ?, ?)",
                rate_tuples
            )
            conn.commit()
    except Exception as e:
        print(f"Error fetching {input_col}: {e}")

conn.commit()
item_count = cur.execute("SELECT count(*) FROM items").fetchone()[0]
rate_count = cur.execute("SELECT count(*) FROM rates").fetchone()[0]
print(f"Done! Seed DB created with {item_count} items and {rate_count} rate combinations.")
conn.close()
