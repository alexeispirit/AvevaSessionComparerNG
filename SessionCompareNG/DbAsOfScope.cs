using System;
using System.Collections.Generic;
using System.Linq;
using Aveva.Core.Database;

namespace SessionCompareNG
{
    public class DbAsOfScope : IDisposable
    {
        private readonly List<Db> _switched = new List<Db>();
        
        private DbAsOfScope() { }

        public static DbAsOfScope Enter(IEnumerable<Db> dbs, DateTime asOf)
        {
            DbAsOfScope scope = new DbAsOfScope();

            try
            {
                foreach (Db db in dbs.Distinct())
                {
                    if (db == null || scope._switched.Contains(db))
                        continue;

                    DbSession s = db.SessionBeforeDate(asOf);
                    if (s == null)
                        s = db.GetFirstSession();
                    
                    if (s == null)
                        continue;

                    if (db.SwitchToOldSession(s))
                        scope._switched.Add(db);
                }
                return scope;
            }
            catch
            {
                scope.Dispose();
                Console.WriteLine("Db switch error");
                throw;
            }
        }

        public void Dispose()
        {
            try
            {
                for (int i = _switched.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        if (_switched[i].IsSwitched())
                        {
                            _switched[i].SwitchBackSession(true);
                        }
                    }
                    catch 
                    {
                        Console.WriteLine("Cannot switch db back");
                    }
                }
            }
            finally
            {
                _switched.Clear();
            }
        }
    }
}
