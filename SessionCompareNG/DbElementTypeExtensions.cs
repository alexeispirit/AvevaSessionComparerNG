using Aveva.Core.Database;
using Aveva.Core.Database.Xml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SessionCompareNG
{
    public static class DbElementTypeExtensions
    {
        public static List<DbAttribute> PossibleAttributes(this DbElementType udet)
        {
            List<DbAttribute> udas = udet.DisplayAttributes().ToList();
            List<DbAttribute> distUdas = DbDistributedAttribute.GetAllDistributedAttributes(udet).Select(d => d.AttributePart).ToList();
            udas.AddRange(distUdas);
            return udas;
        }
    }
}
