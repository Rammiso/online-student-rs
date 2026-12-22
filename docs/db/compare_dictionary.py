#!/usr/bin/env python3
"""
Compares the real database with the data dictionary of Deliverable 2 (section 3): table names, column names and order,
data types, nullability and identity. Run it after every migration. Any difference means fixing the code, or updating
Deliverable 2 if the document is wrong (see the guideline: the dictionary and the database must match).

Needs: pdftotext (poppler-utils), the SQL Server container from docker-compose, and the repository .env.
Usage: python3 docs/db/compare_dictionary.py
"""
import os
import re
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PDF = os.path.join(ROOT, "Deliverable2_Logical_Schema_and_Data_Dictionary.pdf")

QUERY = """SET NOCOUNT ON;
SELECT t.name, c.name,
  UPPER(ty.name) + CASE WHEN ty.name = 'nvarchar' THEN '(' + CAST(c.max_length/2 AS varchar) + ')'
                        WHEN ty.name = 'decimal' THEN '(' + CAST(c.precision AS varchar) + ',' + CAST(c.scale AS varchar) + ')' ELSE '' END,
  c.is_nullable, c.is_identity
FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id JOIN sys.types ty ON ty.user_type_id = c.user_type_id
WHERE t.name <> '__EFMigrationsHistory' ORDER BY t.name, c.column_id"""


def env_password():
    for line in open(os.path.join(ROOT, ".env")):
        if line.startswith("MSSQL_SA_PASSWORD="):
            return line.split("=", 1)[1].strip()
    sys.exit("MSSQL_SA_PASSWORD not found in .env")


def read_dictionary():
    text = subprocess.run(["pdftotext", "-layout", PDF, "-"], capture_output=True, text=True, check=True).stdout
    section = text[text.index("3.    Data Dictionary"):text.index("4.    Traceability")]
    lines = section.splitlines()
    tables, current = {}, None
    type_re = r"((?:TINYINT|SMALLINT|INT|DECIMAL|NVARCHAR|DATETIME2|DATE|BIT)(?:\(\d+(?:,\d+)?\))?)(?: (IDENTITY)\(1,1\))?"
    for i, line in enumerate(lines):
        m = re.match(r"^3\.\d+\s+(\w+)\s*$", line)
        if m:
            current = m.group(1)
            tables[current] = []
            continue
        m = re.match(r"^ (\w+)\s{2,}" + type_re + r"\s", line)
        if m and current:
            # The document wraps "IDENTITY(1,1)" onto the next line for some columns.
            wrapped = i + 1 < len(lines) and re.match(r"^\s+IDENTITY\(1,1\)", lines[i + 1]) is not None
            name = "ApplicationDeadline" if m.group(1) == "ApplicationDeadlin" else m.group(1)  # wrapped name
            nullable = "NOT NULL" not in line and re.search(r"\sNULL\s", line) is not None
            tables[current].append((name, m.group(2), nullable, bool(m.group(3)) or wrapped))
    return tables


def read_database():
    out = subprocess.run(
        ["docker", "exec", "-i", "onlinesrs-sqlserver", "/opt/mssql-tools18/bin/sqlcmd", "-C", "-S", "localhost", "-U", "sa",
         "-P", env_password(), "-d", "OnlineSrs", "-h", "-1", "-W", "-s", "|", "-Q", QUERY],
        capture_output=True, text=True, check=True).stdout
    tables = {}
    for line in out.splitlines():
        p = line.strip().split("|")
        if len(p) == 5:
            tables.setdefault(p[0], []).append((p[1], p[2], p[3] == "1", p[4] == "1"))
    return tables


def main():
    doc, db = read_dictionary(), read_database()
    problems = []
    for table in sorted(set(doc) | set(db)):
        if table not in doc or table not in db:
            problems.append(f"{table}: only in {'the database' if table in db else 'the dictionary'}")
            continue
        if [c[0] for c in doc[table]] != [c[0] for c in db[table]]:
            problems.append(f"{table}: column names or order differ\n  dictionary: {[c[0] for c in doc[table]]}\n  database:   {[c[0] for c in db[table]]}")
            continue
        for d, r in zip(doc[table], db[table]):
            if d != r:
                problems.append(f"{table}.{d[0]}: dictionary {d[1:]} but database {r[1:]}")
    columns = sum(len(v) for v in doc.values())
    print(f"Compared {len(doc)} tables and {columns} columns.")
    if problems:
        print("\n".join(problems))
        sys.exit(1)
    print("No differences.")


if __name__ == "__main__":
    main()
