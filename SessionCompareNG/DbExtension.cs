using Aveva.Core.Database;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SessionCompareNG
{
    public static class DbExtension
    {
        public static DbSession GetFirstSession(this Db db)
        {
            try
            {
                DbSession first = db.Session(1);
                if (first != null)
                    return first;
            }
            catch (InvalidSession)
            {

            }

            DbSession oldest = null;
            DbSession session = db.CurrentSession;

            while (session != null && session.IsValid)
            {
                oldest = session;
                try { session = session.PreviousSession; }
                catch (InvalidSession) { break; }
            }

            return oldest;
        }
    }
}
