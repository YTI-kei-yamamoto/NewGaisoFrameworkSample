using System;
using System.Collections.Generic;
using DatabaseLibrary;

namespace Ymd.Common.Postal
{
    public class PostalDataAccess : IDisposable
    {
        private readonly DatabaseEngine _engine;

        public PostalDataAccess(string dbPath)
        {
            // DatabaseLibrary を使用して SQLite に読み取り専用で接続
            _engine = DatabaseEngine.CreateSqliteEngine(
                dbFilePath: dbPath,
                password: null,
                readOnly: true,
                createIfNotExists: false);
        }

        public List<PostalAddress> SearchByPostalCode(string postalCode, bool ignoreBranch)
        {
            var results = new List<PostalAddress>();
            string searchParam = ignoreBranch ? $"{postalCode}%" : postalCode;

            string table = _engine.EncloseIdentifier("T_PostalCode");
            string f1 = _engine.EncloseIdentifier("全国地方公共団体コード");
            string f3 = _engine.EncloseIdentifier("郵便番号");
            string f4 = _engine.EncloseIdentifier("都道府県カナ");
            string f5 = _engine.EncloseIdentifier("市区町村カナ");
            string f6 = _engine.EncloseIdentifier("町域カナ");
            string f7 = _engine.EncloseIdentifier("都道府県");
            string f8 = _engine.EncloseIdentifier("市区町村");
            string f9 = _engine.EncloseIdentifier("町域");

            string sql = $@"
                SELECT {f1}, {f3}, {f4}, {f5}, {f6}, {f7}, {f8}, {f9}
                FROM {table}
                WHERE {f3} LIKE @Code
                ORDER BY {f1}, {f3}";

            var args = new Dictionary<string, object>
            {
                { "@Code", searchParam }
            };

            var rows = _engine.ExecuteRecordset(sql, args);
            foreach (var row in rows)
            {
                results.Add(new PostalAddress(
                    row.GetValue<string>("全国地方公共団体コード", string.Empty),
                    row.GetValue<string>("郵便番号", string.Empty),
                    row.GetValue<string>("都道府県カナ", string.Empty),
                    row.GetValue<string>("市区町村カナ", string.Empty),
                    row.GetValue<string>("町域カナ", string.Empty),
                    row.GetValue<string>("都道府県", string.Empty),
                    row.GetValue<string>("市区町村", string.Empty),
                    row.GetValue<string>("町域", string.Empty)
                ));
            }
            return results;
        }

        public List<AddressListItem> GetPrefectures()
        {
            var list = new List<AddressListItem>();

            string table = _engine.EncloseIdentifier("T_PostalCode");
            string f1 = _engine.EncloseIdentifier("全国地方公共団体コード");
            string f4 = _engine.EncloseIdentifier("都道府県カナ");
            string f7 = _engine.EncloseIdentifier("都道府県");

            string sql = $@"
                SELECT MIN({f1}) AS Jis, {f7} AS Pref, MIN({f4}) AS PrefKana
                FROM {table}
                GROUP BY {f7}
                ORDER BY MIN({f1})";

            var rows = _engine.ExecuteRecordset(sql, null);
            foreach (var row in rows)
            {
                string pref = row.GetValue<string>("Pref", string.Empty);
                string kana = row.GetValue<string>("PrefKana", string.Empty);
                list.Add(new AddressListItem
                {
                    DisplayText = pref,
                    Kana = kana,
                    KanaRowKey = KanaIndexHelper.GetRowKey(kana, pref)
                });
            }
            return list;
        }

        public List<AddressListItem> GetCities(string prefecture)
        {
            var list = new List<AddressListItem>();

            string table = _engine.EncloseIdentifier("T_PostalCode");
            string f5 = _engine.EncloseIdentifier("市区町村カナ");
            string f7 = _engine.EncloseIdentifier("都道府県");
            string f8 = _engine.EncloseIdentifier("市区町村");

            string sql = $@"
                SELECT {f8} AS City, MIN({f5}) AS CityKana
                FROM {table}
                WHERE {f7} = @Pref
                GROUP BY {f8}
                ORDER BY MIN({f5}), {f8}";

            var args = new Dictionary<string, object>
            {
                { "@Pref", prefecture }
            };

            var rows = _engine.ExecuteRecordset(sql, args);
            foreach (var row in rows)
            {
                string city = row.GetValue<string>("City", string.Empty);
                string kana = row.GetValue<string>("CityKana", string.Empty);
                list.Add(new AddressListItem
                {
                    DisplayText = city,
                    Kana = kana,
                    KanaRowKey = KanaIndexHelper.GetRowKey(kana, city)
                });
            }
            return list;
        }

        public List<AddressListItem> GetTowns(string prefecture, string city, bool candidatesOnly)
        {
            var list = new List<AddressListItem>();

            string table = _engine.EncloseIdentifier("T_PostalCode");
            string f1 = _engine.EncloseIdentifier("全国地方公共団体コード");
            string f3 = _engine.EncloseIdentifier("郵便番号");
            string f4 = _engine.EncloseIdentifier("都道府県カナ");
            string f5 = _engine.EncloseIdentifier("市区町村カナ");
            string f6 = _engine.EncloseIdentifier("町域カナ");
            string f7 = _engine.EncloseIdentifier("都道府県");
            string f8 = _engine.EncloseIdentifier("市区町村");
            string f9 = _engine.EncloseIdentifier("町域");

            string filterSql = candidatesOnly ? $"AND {f9} <> '以下に掲載がない場合'" : string.Empty;
            string sql = $@"
                SELECT {f1}, {f3}, {f4}, {f5}, {f6}, {f7}, {f8}, {f9}
                FROM {table}
                WHERE {f7} = @Pref AND {f8} = @City {filterSql}
                ORDER BY CASE WHEN {f9} = '以下に掲載がない場合' THEN '0' ELSE '1' END, {f6}, {f9}";

            var args = new Dictionary<string, object>
            {
                { "@Pref", prefecture },
                { "@City", city }
            };

            var rows = _engine.ExecuteRecordset(sql, args);
            foreach (var row in rows)
            {
                var addr = new PostalAddress(
                    row.GetValue<string>("全国地方公共団体コード", string.Empty),
                    row.GetValue<string>("郵便番号", string.Empty),
                    row.GetValue<string>("都道府県カナ", string.Empty),
                    row.GetValue<string>("市区町村カナ", string.Empty),
                    row.GetValue<string>("町域カナ", string.Empty),
                    row.GetValue<string>("都道府県", string.Empty),
                    row.GetValue<string>("市区町村", string.Empty),
                    row.GetValue<string>("町域", string.Empty)
                );
                list.Add(new AddressListItem
                {
                    DisplayText = addr.DisplayTown,
                    Kana = addr.TownKana,
                    KanaRowKey = KanaIndexHelper.GetRowKey(addr.TownKana, addr.DisplayTown),
                    AddressData = addr
                });
            }
            return list;
        }

        public void Dispose()
        {
            _engine?.Dispose();
        }
    }
}