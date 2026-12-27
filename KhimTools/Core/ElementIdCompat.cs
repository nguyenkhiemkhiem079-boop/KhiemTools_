using System;
using System.Reflection;
using Autodesk.Revit.DB;

namespace KhimTools.Core
{
    /// <summary>
    /// Provides a single, version-safe way to read the numeric value of an
    /// <see cref="ElementId"/> across Revit API versions (Revit 2020-2026+).
    /// Completely prevents MissingMethodException: Int64 Autodesk.Revit.DB.ElementId.get_Value().
    /// </summary>
    public static class ElementIdCompat
    {
        private static readonly Func<ElementId, long> GetIdValueFunc = InitGetIdValueFunc();

        private static Func<ElementId, long> InitGetIdValueFunc()
        {
            var propValue = typeof(ElementId).GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
            if (propValue != null)
            {
                return id => (long)propValue.GetValue(id, null);
            }

            var propIntValue = typeof(ElementId).GetProperty("IntegerValue", BindingFlags.Public | BindingFlags.Instance);
            if (propIntValue != null)
            {
                return id => (int)propIntValue.GetValue(id, null);
            }
            throw new NotSupportedException("The loaded Revit ElementId API exposes neither Value nor IntegerValue.");
        }

        /// <summary>
        /// Returns the numeric value of the given <see cref="ElementId"/> as a <see cref="long"/>.
        /// Safe for all Revit versions (2020 through 2026+).
        /// </summary>
        public static long ToLongValue(this ElementId id)
        {
            if (id == null) return -1;
            return GetIdValueFunc(id);
        }

        /// <summary>Preserves legacy 32-bit storage with checked overflow, never truncated 64-bit IDs.</summary>
        public static int ToCheckedIntValue(this ElementId id) => checked((int)id.ToLongValue());

        // Revit 2024 introduced the Int64 constructor, including in net48 hosts.
        private static readonly ConstructorInfo LongConstructor = typeof(ElementId).GetConstructor(new[] { typeof(long) });
        private static readonly ConstructorInfo IntConstructor = typeof(ElementId).GetConstructor(new[] { typeof(int) });

        public static ElementId FromLongValue(long value)
        {
            if (LongConstructor != null) return (ElementId)LongConstructor.Invoke(new object[] { value });
            if (IntConstructor != null) return (ElementId)IntConstructor.Invoke(new object[] { checked((int)value) });
            throw new NotSupportedException("No supported numeric ElementId constructor.");
        }

        public static BuiltInCategory GetBuiltInCategoryCompat(this Category category)
        {
            if (category == null) throw new ArgumentNullException(nameof(category));
            return (BuiltInCategory)checked((int)category.Id.ToLongValue());
        }

        /// <summary>
        /// Safe comparison for Category BuiltInCategory matching across Revit versions.
        /// </summary>
        public static bool IsCategory(this Category category, BuiltInCategory builtInCat)
        {
            if (category == null) return false;
            return category.Id.ToLongValue() == (long)builtInCat;
        }
    }
}
