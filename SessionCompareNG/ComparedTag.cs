using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Aveva.Core.Database;
using Aveva.Core.PMLNet;

namespace SessionCompareNG
{
    [PMLNetCallable]
    public class ComparedTag
    {
        public string Name { get; set; }
        public TagState State {  get; set; }
        public TagInfo PreviousSessionTag { get; set; }
        public TagInfo CurrentSessionTag { get; set; }
        public List<ComparedAttribute> Attributes { get; set; }
        public Session PreviousSession { get; set; }
        public Session CurrentSession { get; set; }
        public DateTime PreviousDate { get; set; }
        public DateTime CurrentDate { get; set; }

        public ComparedTag(TagInfo prevSessionTag, TagInfo currSessionTag, TagState state) 
        {
            Check(prevSessionTag, currSessionTag);
            Init(prevSessionTag, currSessionTag, state);
        }

        public ComparedTag(TagInfo someSessionTag, TagState state = TagState.Uncompared)
        {
            if (someSessionTag.IsNull)
            {
                throw new Exception("Tag element required.");
            }

            Init(someSessionTag, someSessionTag, state);
        }

        [PMLNetCallable]
        public ComparedTag(TagInfo someSessionTag)
        {
            if (someSessionTag.IsNull)
            {
                throw new Exception("Tag element required.");
            }

            Init(someSessionTag, someSessionTag, TagState.Uncompared);
        }

        [PMLNetCallable]
        public ComparedTag(TagInfo prevSessionTag, TagInfo currSessionTag)
        {
            Check(prevSessionTag, currSessionTag);
            Init(prevSessionTag, currSessionTag, TagState.Uncompared);
        }

        [PMLNetCallable]
        public ComparedTag() { }

        [PMLNetCallable]
        public void Assign(ComparedTag other)
        {
            Name = other.Name;
            State = other.State;
            PreviousSessionTag = other.PreviousSessionTag;
            CurrentSessionTag = other.CurrentSessionTag;
            Attributes = other.Attributes;
            PreviousSession = other.PreviousSession;
            CurrentSession = other.CurrentSession;
        }

        [PMLNetCallable]
        public Hashtable ModifiedAttributes(bool onlyModified)
        {
            Hashtable results = new Hashtable();
            int i = 1;
            List<ComparedAttribute> attributes = onlyModified ? Attributes.Where(a => a.State == AttributeState.Modified).ToList() : Attributes;
            foreach (ComparedAttribute ca in attributes)
            {
                Hashtable att = ca.ToHashtable();
                results[i++] = att;
            }
            return results;
        }

        public void Init(TagInfo prevSessionTag, TagInfo currSessionTag, TagState state)
        {
            PreviousSessionTag = prevSessionTag;
            CurrentSessionTag = currSessionTag;
            Name = CurrentSessionTag.Name;
            State = state;

            Attributes = new List<ComparedAttribute>();

            foreach (string attrKey in CurrentSessionTag.AttributesDict.Keys)
            {
                string attrName = CurrentSessionTag.AttributesDict[attrKey].Name;
                string attrDesc = CurrentSessionTag.AttributesDict[attrKey].Description;

                Attribute prevAtt;
                Attribute currAtt;

                PreviousSessionTag.AttributesDict.TryGetValue(attrKey.ToLower(), out prevAtt);
                CurrentSessionTag.AttributesDict.TryGetValue(attrKey.ToLower(), out currAtt);

                string prevValue = prevAtt != null ? prevAtt.Value : "unset";
                string currValue = currAtt != null ? currAtt.Value : "unset";

                ComparedAttribute comparedAttribute = new ComparedAttribute(
                    attrName,
                    attrDesc,
                    prevValue,
                    currValue
                );
                Attributes.Add(comparedAttribute);
            }

            PreviousDate = PreviousSessionTag.Date;
            CurrentDate = CurrentSessionTag.Date;

            if ((State == TagState.Modified || State == TagState.Uncompared) && AttributesEqual())
                State = TagState.Idle;
        }

        private bool AttributesEqual()
        {
            return Attributes.All(a => a.NewValue == a.OldValue);
        }

        public void Check(TagInfo prevSessionTag, TagInfo currSessionTag)
        {
            if (prevSessionTag.IsNull || currSessionTag.IsNull)
            {
                throw new Exception("Two TagInfo objects required.");
            }

            //if (prevSessionTag.Name != currSessionTag.Name)
            //{
            //    throw new Exception("Tags have different names.");
            //}

            if (prevSessionTag.UDET.Name != currSessionTag.UDET.Name)
            {
                throw new Exception("Tags have different UDET.");
            }
        }

        public void WriteXml(XmlWriter writer)
        {
            writer.WriteStartElement("Tag");
            writer.WriteAttributeString("Name", Name);
            writer.WriteAttributeString("State", State.ToString());
            writer.WriteAttributeString("PreviousRef", PreviousSessionTag.RefNo);
            writer.WriteAttributeString("CurrentRef", CurrentSessionTag.RefNo);
            //PreviousSession.WriteXml(writer, SessionType.Previous);
            //CurrentSession.WriteXml(writer, SessionType.Current);
            writer.WriteStartElement("Attributes");
            Attributes.ForEach(attr => attr.WriteXml(writer));
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        public void DebugPrint()
        {
            Console.WriteLine($"{Name} [{State.ToString()}]");
            switch(State)
            {
                case TagState.New:
                case TagState.Deleted:
                case TagState.Idle:
                    CurrentSession.DebugPrint();
                    break;
                case TagState.Modified:
                case TagState.Uncompared:
                default:
                    PreviousSession.DebugPrint();
                    CurrentSession.DebugPrint();
                    break;
            }
            foreach (ComparedAttribute att in Attributes.Where(x => x.State == AttributeState.Modified))
            {
                att.DebugPrint();
            }
        }
    }
}
