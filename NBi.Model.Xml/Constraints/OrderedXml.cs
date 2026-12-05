using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;
using NBi.Model.Xml.Items;
using NBi.Model.Xml.Items.Ranges;
using NBi.Model.Xml.Settings;
using NBi.Model.Xml.Systems;

namespace NBi.Model.Xml.Constraints;

public class OrderedXml : AbstractConstraintXml
{
    [XmlIgnore()]
    public override DefaultXml? Default
    {
        get { return base.Default; }
        set
        {
            base.Default = value;
            if (Query != null)
                Query.Default = value;
        }
    }

    [XmlAttribute("descending")]
    [DefaultValue(false)]
    public bool Descending { get; set; }

    [XmlAttribute("rule")]
    public Order Rule { get; set; }

    [XmlArray("rule-definition")]
    [XmlArrayItem(Type = typeof(string), ElementName = "item")]
    public List<object> Definition { get; set; }

    /// <summary>
    /// This property is there to control the serialization of the Definition object. If there is no definition (or an empty one), the field will not be part the output.
    /// </summary>
    /// <value>Whether the definition contains any elements.</value>
    [XmlIgnore]
    public bool DefinitionSpecified
    {
        get
        {
            return !(Definition == null || Definition.Count == 0);
        }
        set
        {
            return;
        }
    }

    [XmlElement("one-column-query")]
    public QueryXml? Query { get; set; }

    public OrderedXml()
    {
        Definition = [];
    }

    public enum Order
    {
        [XmlEnum(Name = "alphabetical")]
        Alphabetical = 0,
        [XmlEnum(Name = "chronological")]
        Chronological = 1,
        [XmlEnum(Name = "numerical")]
        Numerical = 2,
        [XmlEnum(Name = "specific")]
        Specific = 3,
        [XmlEnum(Name = "letter-by-letter")]
        LetterByLetter = 4
    }
}
