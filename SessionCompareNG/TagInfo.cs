using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Aveva.Core.Database;
using Aveva.Core.PMLNet;
using Aveva.Core.Database.View;
using Aveva.Core.Utilities.CommandLine;
using Aveva.Engineering.Grids.Implementation;
using Aveva.Core.Database.Xml;
using System.Runtime.CompilerServices;

namespace SessionCompareNG
{
    [PMLNetCallable]
    public class TagInfo
    {
        public Db Db;
        public DbSession Session;
        public DbElementType UDET;
        public DbElement DbElement;
        public string RefNo;
        public string Name;
        public int SessionNumber;
        public DateTime Date;
        public bool IsNull;
        ListDefinition LstDef;
        public List<DbAttribute> PossibleAttributes = new List<DbAttribute>();
        public Dictionary<string, Attribute> AttributesDict = new Dictionary<string, Attribute>();

        [PMLNetCallable]
        public TagInfo() { }

        [PMLNetCallable]
        public TagInfo(string dbName, string udetName, string tagName, double sessionNo) 
        {
            Init(dbName, udetName, tagName, (int)sessionNo);
            ProcessAttributeValues(AttributeCollect.ALL);
        }

        [PMLNetCallable]
        public TagInfo(string dbName, string udetName, string tagName, double sessionNo, string lstRef)
        {
            Init(dbName, udetName, tagName, (int)sessionNo);
            LstDef = new ListDefinition(lstRef);
            ProcessAttributeValues(AttributeCollect.LSTDEF);
        }

        public TagInfo(string dbName, string udetName, string tagName, double sessionNo, ListDefinition lstDef)
        {
            Init(dbName, udetName, tagName, (int)sessionNo);
            LstDef = lstDef;
            ProcessAttributeValues(AttributeCollect.LSTDEF);
        }

        [PMLNetCallable]
        public TagInfo(string dbName, string udetName, string tagName, string dateStr)
        {
            DateTime date = DateTime.Parse(dateStr);
            Init(dbName, udetName, tagName, date);
            ProcessAttributeValues(AttributeCollect.ALL);
        }

        [PMLNetCallable]
        public TagInfo(string dbName, string udetName, string tagName, string dateStr, string lstRef)
        {
            DateTime date = DateTime.Parse(dateStr);
            Init(dbName, udetName, tagName, date);
            LstDef = new ListDefinition(lstRef);
            ProcessAttributeValues(AttributeCollect.LSTDEF);
        }

        [PMLNetCallable]
        public void Assign(TagInfo that)
        {
            Db = that.Db;
            Session = that.Session;
            UDET = that.UDET;
            DbElement = that.DbElement;
            LstDef = that.LstDef;
            RefNo = that.RefNo;
            Name = that.Name;
            Date = that.Date;
            SessionNumber = that.SessionNumber;
            IsNull = that.IsNull;
            PossibleAttributes = that.PossibleAttributes;
            AttributesDict = that.AttributesDict;
        }

        [PMLNetCallable]
        public Hashtable Attributes()
        {
            Hashtable result = new Hashtable();
            int i = 0;
            foreach (string key in AttributesDict.Keys)
            {
                Hashtable attHashtable = new Hashtable();
                attHashtable[1] = AttributesDict[key].OriginalName;
                attHashtable[2] = AttributesDict[key].Value;
                result[++i] = attHashtable;
            }
            return result;
        }

        [PMLNetCallable]
        public string Attribute(string name)
        {
            Attribute attValue = new Attribute(String.Empty, String.Empty, String.Empty, String.Empty);
            AttributesDict.TryGetValue(name.ToLower(), out attValue);
            return attValue.Value;
        }

        [PMLNetCallable]
        public void Print()
        {
            foreach (string key in AttributesDict.Keys)
            {
                Command command = Command.CreateCommand($"$P <{AttributesDict[key].Name}>: {AttributesDict[key].Value}");
                command.RunInPdms();
            }
        }

        private void Init(string dbName, string udetName, string tagName, int sessionNo)
        {
            Name = tagName;
            SessionNumber = sessionNo;
            Db = Database(dbName);
            Session = DbSession(Db, SessionNumber);
            Date = Session.Date;
            UDET = Udet(udetName);
            PossibleAttributes = UDET.PossibleAttributes();
        }

        private void Init(string dbName, string udetName, string tagName, DateTime date)
        {
            Name = tagName;
            Date = date.ToLocalTime();
            UDET = Udet(udetName);
            PossibleAttributes = UDET.PossibleAttributes();
        }

        private Db Database(string dbName) 
        {
            MDB mdb = MDB.CurrentMDB;
            Db db = mdb.GetDBArray().Where(d => d.Name == dbName).FirstOrDefault();
            if (db == null)
            {
                throw new Exception($"No database found with name {dbName}.");
            }
            return db;
        }

        private DbSession DbSession(Db db, int sessionNo)
        {
            DbSession session = db.Session(sessionNo);
            if (!session.IsValid)
            {
                throw new Exception($"Invalid Session in database {db.Name}.");
            }
            return session;
        }

        private DbElementType Udet(string udetName)
        {
            DbElementType[] udets = DbElementType.GetAllUdets();
            DbElementType[] types = DbElementType.GetAllElementTypes();
            DbElementType[] allTypes = udets.Concat(types).ToArray();
            DbElementType result = allTypes.Where(u => u.Name == udetName).FirstOrDefault();
            if (result == null)
            {
                throw new Exception($"No UDET or TYPE {udetName} found");
            }
            return result;
        }

        private void ProcessAttributeValues(AttributeCollect ac)
        {
            DbElement dbEle = DbElement.GetElement(Name);
            DateTime asOf;

            if ((dbEle == null || dbEle.IsNull) && Session != null)
                asOf = Session.Date.AddSeconds(1);
            else
                asOf = dbEle.GetMinCreationDate(Date.AddSeconds(1));            

            List<Db> dbs = MDB.CurrentMDB.GetDBArray(DbType.Engineering).ToList();

            using (DbAsOfScope.Enter(dbs, asOf))
            {
                DbElement = DbElement.GetElement(Name);

                if (!DbElement.IsNull)
                {
                    IsNull = false;
                    RefNo = DbElement.GetRef();
                    if (ac == AttributeCollect.ALL)
                    {
                        AttributesDict = ProcessAttributes();
                    }
                    else
                    {
                        AttributesDict = ProcessLstDefAttrbutes();
                    }
                }
                else
                {
                    IsNull = true;
                }
            }
        }

        private Dictionary<string, Attribute> ProcessLstDefAttrbutes()
        {
            Dictionary<string, Attribute> attributes = new Dictionary<string, Attribute>();

            Hashtable columnDefTable = LstDef.ColDefinition;
            List<double> columnDefKeys = columnDefTable.Keys.Cast<double>().OrderBy(x => x).ToList();
            DbView dbView = LstDef.GetDbView();

            foreach (double key in columnDefKeys)
            {
                ColumnDefinition colDef = (ColumnDefinition)columnDefTable[key];
                if (!colDef.IsHidden && colDef.ColumnDataType != "System.Drawing.Image")
                {
                    try
                    {
                        IColumn column = dbView.Columns.First(x => x.ColumnName == colDef.Key);

                        DbViewElement dbViewElement = new DbViewElement(DbElement, dbView);
                        object obj = column.GetValue(dbViewElement);
                        string value = ObjectAsString.ToString(obj);
                        attributes.Add(colDef.Key.ToLower(), new Attribute(colDef.Key, colDef.Key, colDef.Title, value));
                    } 
                    catch(Exception ex)
                    {
                        Console.WriteLine($"Field {colDef.Key} not found in {dbView.NAME}");
                    }
                }
            }

            return attributes;
        }


        private Dictionary<string, Attribute> ProcessAttributes()
        {
            Dictionary<string, Attribute> attributes = new Dictionary<string, Attribute>();

            attributes.Add("ref", new Attribute("refno", "RefNo", "Reference Number", RefNo));

            foreach (DbAttribute dbAttribute in PossibleAttributes)
            {
                string origAttrName = dbAttribute.Name;
                string attrName = origAttrName.ToLower();
                string attrValue = DbElement.GetAttributeValueAsString(dbAttribute);
                string attrDesc = dbAttribute.Description;
                attributes.Add(attrName, new Attribute(attrName, origAttrName, attrDesc, attrValue));
            }
            
            return attributes;
        }
    }
}
