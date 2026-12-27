using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Java21VisualTutorWpf.Data
{
    /// <summary>
    /// 100% Pure C# UTF-8 safe P/Invoke wrapper for Windows built-in winsqlite3.dll.
    /// Zero third-party NuGet or native DLL bundling required on Windows 10/11!
    /// </summary>
    public sealed class SqliteConnectionHandle : IDisposable
    {
        private const int SQLITE_OK = 0;
        private const int SQLITE_ROW = 100;
        private const int SQLITE_DONE = 101;
        private const int SQLITE_OPEN_READWRITE = 0x00000002;
        private const int SQLITE_OPEN_CREATE = 0x00000004;
        private const int SQLITE_OPEN_FULLMUTEX = 0x00010000;
        private const int SQLITE_NULL = 5;
        private static readonly IntPtr SQLITE_TRANSIENT = new IntPtr(-1);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_libversion();

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_open_v2(byte[] filenameUtf8, out IntPtr ppDb, int flags, IntPtr zVfs);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_close_v2(IntPtr db);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_busy_timeout(IntPtr db, int ms);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_errmsg(IntPtr db);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_exec(IntPtr db, byte[] sqlUtf8, IntPtr callback, IntPtr arg, out IntPtr errMsg);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void sqlite3_free(IntPtr ptr);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sqlUtf8, int nByte, out IntPtr ppStmt, out IntPtr pzTail);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_step(IntPtr stmt);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_finalize(IntPtr stmt);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_null(IntPtr stmt, int idx);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_int64(IntPtr stmt, int idx, long val);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_double(IntPtr stmt, int idx, double val);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_text(IntPtr stmt, int idx, byte[] valUtf8, int nByte, IntPtr destructor);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_column_count(IntPtr stmt);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_column_name(IntPtr stmt, int idx);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_column_type(IntPtr stmt, int idx);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern long sqlite3_column_int64(IntPtr stmt, int idx);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern double sqlite3_column_double(IntPtr stmt, int idx);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_column_text(IntPtr stmt, int idx);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_column_bytes(IntPtr stmt, int idx);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern long sqlite3_last_insert_rowid(IntPtr db);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_changes(IntPtr db);

        private IntPtr _db;

        public static string GetLibraryVersion()
        {
            return ReadNullTerminatedUtf8(sqlite3_libversion());
        }

        public SqliteConnectionHandle(string dbPath)
        {
            byte[] pathBytes = ToNullTerminatedUtf8(dbPath);
            int rc = sqlite3_open_v2(pathBytes, out _db, SQLITE_OPEN_READWRITE | SQLITE_OPEN_CREATE | SQLITE_OPEN_FULLMUTEX, IntPtr.Zero);
            if (rc != SQLITE_OK)
            {
                string msg = _db != IntPtr.Zero ? ReadNullTerminatedUtf8(sqlite3_errmsg(_db)) : ("rc=" + rc);
                if (_db != IntPtr.Zero)
                {
                    sqlite3_close_v2(_db);
                    _db = IntPtr.Zero;
                }
                throw new InvalidOperationException("無法開啟 SQLite 資料庫 (" + dbPath + "): " + msg);
            }
            sqlite3_busy_timeout(_db, 15000);
            ExecuteScript("PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;");
        }

        public void ExecuteScript(string sql)
        {
            IntPtr errPtr;
            int rc = sqlite3_exec(_db, ToNullTerminatedUtf8(sql), IntPtr.Zero, IntPtr.Zero, out errPtr);
            if (rc != SQLITE_OK)
            {
                string err = errPtr != IntPtr.Zero ? ReadNullTerminatedUtf8(errPtr) : ReadNullTerminatedUtf8(sqlite3_errmsg(_db));
                if (errPtr != IntPtr.Zero) sqlite3_free(errPtr);
                throw new InvalidOperationException("SQLite script 執行失敗: " + err);
            }
        }

        public int ExecuteNonQuery(string sql, params object[] parameters)
        {
            IntPtr stmt = PrepareAndBind(sql, parameters);
            try
            {
                int rc = sqlite3_step(stmt);
                if (rc != SQLITE_DONE && rc != SQLITE_ROW)
                {
                    throw new InvalidOperationException("SQLite step 失敗 (" + rc + "): " + ReadNullTerminatedUtf8(sqlite3_errmsg(_db)));
                }
                return sqlite3_changes(_db);
            }
            finally
            {
                sqlite3_finalize(stmt);
            }
        }

        public long LastInsertRowId()
        {
            return sqlite3_last_insert_rowid(_db);
        }

        public List<SqliteRow> Query(string sql, params object[] parameters)
        {
            var rows = new List<SqliteRow>();
            IntPtr stmt = PrepareAndBind(sql, parameters);
            try
            {
                int colCount = sqlite3_column_count(stmt);
                string[] colNames = new string[colCount];
                for (int i = 0; i < colCount; i++)
                {
                    colNames[i] = ReadNullTerminatedUtf8(sqlite3_column_name(stmt, i));
                }

                while (true)
                {
                    int rc = sqlite3_step(stmt);
                    if (rc == SQLITE_ROW)
                    {
                        var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                        for (int i = 0; i < colCount; i++)
                        {
                            int t = sqlite3_column_type(stmt, i);
                            if (t == SQLITE_NULL)
                            {
                                dict[colNames[i]] = null;
                            }
                            else if (t == 1) // INTEGER
                            {
                                dict[colNames[i]] = sqlite3_column_int64(stmt, i);
                            }
                            else if (t == 2) // FLOAT
                            {
                                dict[colNames[i]] = sqlite3_column_double(stmt, i);
                            }
                            else
                            {
                                IntPtr txtPtr = sqlite3_column_text(stmt, i);
                                int len = sqlite3_column_bytes(stmt, i);
                                if (txtPtr == IntPtr.Zero || len <= 0)
                                {
                                    dict[colNames[i]] = "";
                                }
                                else
                                {
                                    byte[] buf = new byte[len];
                                    Marshal.Copy(txtPtr, buf, 0, len);
                                    dict[colNames[i]] = Encoding.UTF8.GetString(buf);
                                }
                            }
                        }
                        rows.Add(new SqliteRow(dict));
                    }
                    else if (rc == SQLITE_DONE)
                    {
                        break;
                    }
                    else
                    {
                        throw new InvalidOperationException("SQLite 查詢失敗 (" + rc + "): " + ReadNullTerminatedUtf8(sqlite3_errmsg(_db)));
                    }
                }
            }
            finally
            {
                sqlite3_finalize(stmt);
            }
            return rows;
        }

        public SqliteRow QueryFirstOrDefault(string sql, params object[] parameters)
        {
            var list = Query(sql, parameters);
            return list.Count > 0 ? list[0] : null;
        }

        private IntPtr PrepareAndBind(string sql, object[] parameters)
        {
            byte[] sqlBytes = ToNullTerminatedUtf8(sql);
            IntPtr stmt;
            IntPtr tail;
            int rc = sqlite3_prepare_v2(_db, sqlBytes, sqlBytes.Length - 1, out stmt, out tail);
            if (rc != SQLITE_OK)
            {
                throw new InvalidOperationException("SQLite prepare 失敗 (" + rc + "): " + ReadNullTerminatedUtf8(sqlite3_errmsg(_db)) + "\nSQL: " + sql);
            }

            if (parameters != null)
            {
                for (int i = 0; i < parameters.Length; i++)
                {
                    int bindIdx = i + 1;
                    object val = parameters[i];
                    int brc;
                    if (val == null || val == DBNull.Value)
                    {
                        brc = sqlite3_bind_null(stmt, bindIdx);
                    }
                    else if (val is int)
                    {
                        brc = sqlite3_bind_int64(stmt, bindIdx, (int)val);
                    }
                    else if (val is long)
                    {
                        brc = sqlite3_bind_int64(stmt, bindIdx, (long)val);
                    }
                    else if (val is bool)
                    {
                        brc = sqlite3_bind_int64(stmt, bindIdx, ((bool)val) ? 1L : 0L);
                    }
                    else if (val is double)
                    {
                        brc = sqlite3_bind_double(stmt, bindIdx, (double)val);
                    }
                    else if (val is float)
                    {
                        brc = sqlite3_bind_double(stmt, bindIdx, (float)val);
                    }
                    else
                    {
                        byte[] utf8 = Encoding.UTF8.GetBytes(Convert.ToString(val) ?? "");
                        brc = sqlite3_bind_text(stmt, bindIdx, utf8, utf8.Length, SQLITE_TRANSIENT);
                    }

                    if (brc != SQLITE_OK)
                    {
                        sqlite3_finalize(stmt);
                        throw new InvalidOperationException("SQLite bind 參數 #" + bindIdx + " 失敗: " + ReadNullTerminatedUtf8(sqlite3_errmsg(_db)));
                    }
                }
            }

            return stmt;
        }

        private static byte[] ToNullTerminatedUtf8(string s)
        {
            byte[] raw = Encoding.UTF8.GetBytes(s ?? "");
            byte[] res = new byte[raw.Length + 1];
            Buffer.BlockCopy(raw, 0, res, 0, raw.Length);
            res[raw.Length] = 0;
            return res;
        }

        private static string ReadNullTerminatedUtf8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return "";
            int len = 0;
            while (Marshal.ReadByte(ptr, len) != 0) len++;
            if (len == 0) return "";
            byte[] buf = new byte[len];
            Marshal.Copy(ptr, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }

        public void Dispose()
        {
            if (_db != IntPtr.Zero)
            {
                sqlite3_close_v2(_db);
                _db = IntPtr.Zero;
            }
        }
    }

    public sealed class SqliteRow
    {
        private readonly Dictionary<string, object> _cols;

        public SqliteRow(Dictionary<string, object> cols)
        {
            _cols = cols;
        }

        public string GetString(string name, string fallback = "")
        {
            object v;
            if (!_cols.TryGetValue(name, out v) || v == null) return fallback;
            return Convert.ToString(v) ?? fallback;
        }

        public string GetNullableString(string name)
        {
            object v;
            if (!_cols.TryGetValue(name, out v) || v == null) return null;
            return Convert.ToString(v);
        }

        public int GetInt(string name, int fallback = 0)
        {
            object v;
            if (!_cols.TryGetValue(name, out v) || v == null) return fallback;
            return Convert.ToInt32(v);
        }

        public double GetDouble(string name, double fallback = 0.0)
        {
            object v;
            if (!_cols.TryGetValue(name, out v) || v == null) return fallback;
            return Convert.ToDouble(v);
        }
    }
}
