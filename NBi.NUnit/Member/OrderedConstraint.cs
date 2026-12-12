using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using NBi.Core.Analysis.Member;
using NBi.Core.Analysis.Request;
using NUnit.Framework.Constraints;
using NUnitCtr = NUnit.Framework.Constraints;
using NBi.Framework;
using System.Data;
using NBi.Core.ResultSet;
using NBi.Core.Query.Resolver;
using NBi.Core.Query;
using System.Linq;
using NBi.Core.Query.Execution;
using NBi.Extensibility.Query;

namespace NBi.NUnit.Member
{
	public class OrderedConstraint : AbstractMembersConstraint
	{
		private bool reversed;
		private IList<object> specific;
		private IQuery query;

		/// <summary>
		/// Construct a CollectionContainsConstraint specific for Members
		/// </summary>
		/// <param name="expected"></param>
		public OrderedConstraint()
		{
			Comparer = new AlphabeticalComparer();
		}

        #region Modifiers
		/// <summary>
		/// Flag the constraint to ignore case and return self.
		/// </summary>
		/// <value>The constraint configured for descending order.</value>
		public OrderedConstraint Descending
		{
			get
			{
				reversed = true;
				return this;
			}
		}

		/// <summary>
		/// Flag the constraint to use StringComparaison.
		/// </summary>
		/// <value>The constraint configured to compare member captions as text.</value>
		public OrderedConstraint Alphabetical
		{
			get
			{
				Comparer = new AlphabeticalComparer();
				return this;
			}
		}

		/// <summary>
		/// Compare member captions using invariant culture, ignoring case, whitespace, punctuation, and other symbols.
		/// </summary>
		/// <value>The constraint configured to compare captions letter by letter.</value>
		public OrderedConstraint LetterByLetter
		{
			get
			{
				var comparer = StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreSymbols);
				Comparer = new AlphabeticalComparer(comparer, "letter by letter");
				return this;
			}
		}

		/// <summary>
		/// Flag the constraint to use DateTimeComparaison.
		/// </summary>
		/// <value>The constraint configured to compare member captions as dates.</value>
		public OrderedConstraint Chronological
		{
			get
			{
				Comparer = new ChronologicalComparer();
				return this;
			}
		}

		/// <summary>
		/// Flag the constraint to use DecimalComparaison.
		/// </summary>
		/// <value>The constraint configured to compare member captions as numbers.</value>
		public OrderedConstraint Numerical
		{
			get
			{
				Comparer = new NumericalComparer();
				return this;
			}
		}

		/// <summary>
		/// Flag the constraint to use DecimalComparaison.
		/// </summary>
		public OrderedConstraint Specific(IList<Object> definition)
		{
			specific = definition;
			Comparer = null;
			return this;
		}

		public OrderedConstraint Specific(IQuery query)
        {
            this.query = query;
            Comparer = null;
            return this;
        }

		protected override NUnitCtr.Constraint BuildInternalConstraint()
		{
			var ctr = new CollectionOrderedConstraint();
			if (this.reversed)
				ctr = ctr.Descending;
			if (Comparer != null) //Should only happens if specific is called
				ctr = ctr.Using(Comparer);
			return ctr;
		}

		#endregion

		protected override bool DoMatch(NUnitCtr.Constraint ctr)
		{
				if (specific == null)
					return ctr.ApplyTo(actual).IsSuccess;
				else
					return SpecificMatches(actual);
		}

		protected bool SpecificMatches(object actual)
		{
			int index=0;

			foreach (var item in (IEnumerable<Object>)actual)
			{
				var itemComparable = item is NBi.Core.Analysis.Member.Member ? ((NBi.Core.Analysis.Member.Member)item).Caption : item;

				int i = specific.IndexOf(itemComparable);

				if (i > -1) //found
				{
					if (i < index)
						return false;
					else
						index = i;
				}
			}

			return true;
		}

		protected override void PreInitializeMatching()
        {
            base.PreInitializeMatching();
            if (query is IQuery)
                specific = GetMembersFromResultSet(query as IQuery);
        }

		protected IList<object> GetMembersFromResultSet(IQuery query)
        {
            var engineFactory = new ExecutionEngineFactory();
            var qe = engineFactory.Instantiate(query);
            var members = qe.ExecuteList<string>();

            return members.Cast<object>().ToList();
        }

		/// <summary>
		/// Write the constraint description to a MessageWriter
		/// </summary>
		/// <param name="writer">The writer on which the description is displayed</param>
		public override void WriteDescriptionTo(NUnitCtr.MessageWriter writer)
		{
			writer.Write(string.Format("On perspective \"{0}\", the {1} of \"{2}\" are ordered {3}{4}"
															, Request.Perspective
															, Request.Function.ToLower()
															, Request.Path
															, Comparer == null ? "specifically" : ((IComparerWithLabel)Comparer).Label
															, reversed ? "(descending)" : string.Empty));
		}

		public override void WriteActualValueTo(NUnitCtr.MessageWriter writer)
		{
			base.WriteActualValueTo(writer);
			if (Comparer == null || actual is not MemberResult members)
				return;

			for (var index = 1; index < members.Count; index++)
			{
				var previous = members[index - 1];
				var current = members[index];
				var comparison = Comparer.Compare(previous, current);
				if ((reversed && comparison < 0) || (!reversed && comparison > 0))
				{
					writer.WriteLine();
					writer.Write($"  First out-of-order pair at positions {index} and {index + 1}: '{previous.Caption}' followed by '{current.Caption}'.");
					return;
				}
			}
		}

		protected interface IComparerWithLabel : IComparer
		{
			string Label { get; }
		}

		protected class AlphabeticalComparer : IComparerWithLabel
		{
			private readonly IComparer internalComparer;

			public AlphabeticalComparer()
				: this(StringComparer.InvariantCultureIgnoreCase, "alphabetically")
			{
			}

			public AlphabeticalComparer(IComparer comparer, string label)
			{
				internalComparer = comparer;
				Label = label;
			}

			public string Label { get; }

			int IComparer.Compare(Object x, Object y)
			{
				x = x is NBi.Core.Analysis.Member.Member ? ((NBi.Core.Analysis.Member.Member)x).Caption : x;
				y = y is NBi.Core.Analysis.Member.Member ? ((NBi.Core.Analysis.Member.Member)y).Caption : y;

				return internalComparer.Compare(x, y);
			}
		}

		protected class ChronologicalComparer : IComparerWithLabel
		{
			public ChronologicalComparer()
			{
			}

			public string Label
			{
				get
				{
					return "chronologically";
				}
			}

			int IComparer.Compare(Object x, Object y)
			{
				x = x is NBi.Core.Analysis.Member.Member ? ((NBi.Core.Analysis.Member.Member)x).Caption : x;
				y = y is NBi.Core.Analysis.Member.Member ? ((NBi.Core.Analysis.Member.Member)y).Caption : y;

				if (x is DateTime && y is DateTime)
					return DateTime.Compare((DateTime)x,(DateTime)y);
				if (x is DateTime && y is String)
				{
					if (DateTime.TryParse((string)y, out var newY))
						return DateTime.Compare((DateTime)x, newY);
					else
						return 0;
						//throw new ArgumentException(string.Format("'{0}' cannot be converted to DateTime", y));
				}
				if (x is String && y is DateTime)
				{
					if (DateTime.TryParse((string)x, out var newX))
						return DateTime.Compare(newX, (DateTime)y);
					else
						return 0;
						//throw new ArgumentException(string.Format("'{0}' cannot be converted to DateTime", x));
				}
				if (x is String && y is String)
				{
					if (DateTime.TryParse((string)x, out var newX) && DateTime.TryParse((string)y, out var newY))
						return DateTime.Compare(newX, newY);
					else
						return 0;
						//throw new ArgumentException(string.Format("'{0}' of type '{1}' or '{2}' of type '{3}' cannot be converted to DateTime", x, x.GetType().Name, y, y.GetType().Name));
				}

				throw new ArgumentException(string.Format("'{0}' or '{1}' cannot be compared chronologically", x.GetType().Name, y.GetType().Name));
			}
		}

		protected class NumericalComparer : IComparerWithLabel
		{
			public NumericalComparer()
			{
			}

			public string Label
			{
				get
				{
					return "numerically";
				}
			}

			int IComparer.Compare(Object x, Object y)
			{
				x = x is NBi.Core.Analysis.Member.Member ? ((NBi.Core.Analysis.Member.Member)x).Caption : x;
				y = y is NBi.Core.Analysis.Member.Member ? ((NBi.Core.Analysis.Member.Member)y).Caption : y;

				if (Decimal.TryParse(x.ToString(), out var newX) && Decimal.TryParse(y.ToString(), out var newY))
					return Decimal.Compare(newX, newY);
				else
					return 0;
					//throw new ArgumentException(string.Format("'{0}' of type '{1}' or '{2}' of type '{3}' cannot be converted to Decimal", x, x.GetType().Name, y, y.GetType().Name));
			}
		}
	}
}
