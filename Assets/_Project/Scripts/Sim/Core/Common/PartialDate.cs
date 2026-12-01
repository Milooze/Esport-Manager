using System;
using System.Globalization;

namespace EM.Sim.Core.Common
{
    /// <summary>Précision d'une date partielle.</summary>
    public enum DatePrecision
    {
        /// <summary>Date absente (valeur par défaut) : refusée quand la date est obligatoire.</summary>
        Unknown = 0,
        Year = 1,
        Month = 2,
        Day = 3,
    }

    /// <summary>
    /// Date dont on ne connaît parfois que l'année ou le mois : « 2019 », « 2019-05 » ou « 2019-05-14 » (ADR-034).
    /// Compléter une date partielle par un jour inventé serait inventer un fait ; elle garde donc sa précision.
    /// Pour la simulation, une date partielle se résout à son premier jour possible (<see cref="Earliest"/>).
    /// </summary>
    public readonly struct PartialDate : IEquatable<PartialDate>
    {
        /// <summary>Dernière année admise : 9999 est refusée pour que LatestExclusive (le lendemain) ne déborde jamais de DateTime.</summary>
        public const int MaxYear = 9998;

        public PartialDate(int year)
            : this(year, 0, 0, DatePrecision.Year)
        {
        }

        public PartialDate(int year, int month)
            : this(year, month, 0, DatePrecision.Month)
        {
        }

        public PartialDate(int year, int month, int day)
            : this(year, month, day, DatePrecision.Day)
        {
        }

        private PartialDate(int year, int month, int day, DatePrecision precision)
        {
            if (year < 1 || year > MaxYear) throw new ArgumentOutOfRangeException(nameof(year));
            if (precision >= DatePrecision.Month && (month < 1 || month > 12)) throw new ArgumentOutOfRangeException(nameof(month));
            if (precision == DatePrecision.Day && (day < 1 || day > DateTime.DaysInMonth(year, month))) throw new ArgumentOutOfRangeException(nameof(day));
            Year = year;
            Month = precision >= DatePrecision.Month ? month : 0;
            Day = precision == DatePrecision.Day ? day : 0;
            Precision = precision;
        }

        public int Year { get; }

        /// <summary>Mois (1 à 12), 0 si seule l'année est connue.</summary>
        public int Month { get; }

        /// <summary>Jour du mois, 0 si le jour n'est pas connu.</summary>
        public int Day { get; }

        public DatePrecision Precision { get; }

        /// <summary>Faux pour la valeur par défaut : la date n'a pas été écrite.</summary>
        public bool IsSet => Precision != DatePrecision.Unknown;

        /// <summary>Premier jour possible : le 1er janvier pour une année, le 1er du mois pour un mois.</summary>
        public DateTime Earliest
        {
            get
            {
                RequireSet();
                return new DateTime(Year, Month == 0 ? 1 : Month, Day == 0 ? 1 : Day);
            }
        }

        /// <summary>Lendemain du dernier jour possible (exclu) : la fin de l'année, du mois ou du jour.</summary>
        public DateTime LatestExclusive
        {
            get
            {
                RequireSet();
                switch (Precision)
                {
                    case DatePrecision.Year: return new DateTime(Year, 1, 1).AddYears(1);
                    case DatePrecision.Month: return new DateTime(Year, Month, 1).AddMonths(1);
                    default: return new DateTime(Year, Month, Day).AddDays(1);
                }
            }
        }

        /// <summary>Date précise au jour.</summary>
        public static PartialDate FromDate(DateTime date) => new PartialDate(date.Year, date.Month, date.Day);

        /// <summary>Lit « AAAA », « AAAA-MM » ou « AAAA-MM-JJ » (chiffres ASCII, date existante) ; faux sinon.</summary>
        public static bool TryParse(string text, out PartialDate date)
        {
            date = default;
            if (text == null) return false;
            var parts = text.Split('-');
            if (parts.Length < 1 || parts.Length > 3) return false;
            if (!TryDigits(parts[0], 4, out int year) || year < 1 || year > MaxYear) return false;
            if (parts.Length == 1)
            {
                date = new PartialDate(year);
                return true;
            }

            if (!TryDigits(parts[1], 2, out int month) || month < 1 || month > 12) return false;
            if (parts.Length == 2)
            {
                date = new PartialDate(year, month);
                return true;
            }

            if (!TryDigits(parts[2], 2, out int day) || day < 1 || day > DateTime.DaysInMonth(year, month)) return false;
            date = new PartialDate(year, month, day);
            return true;
        }

        /// <summary>« AAAA », « AAAA-MM » ou « AAAA-MM-JJ » selon la précision ; chaîne vide pour une date absente.</summary>
        public override string ToString()
        {
            switch (Precision)
            {
                case DatePrecision.Year: return Year.ToString("D4", CultureInfo.InvariantCulture);
                case DatePrecision.Month: return Year.ToString("D4", CultureInfo.InvariantCulture) + "-" + Month.ToString("D2", CultureInfo.InvariantCulture);
                case DatePrecision.Day: return Earliest.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                default: return string.Empty;
            }
        }

        public bool Equals(PartialDate other) => Year == other.Year && Month == other.Month && Day == other.Day && Precision == other.Precision;

        public override bool Equals(object obj) => obj is PartialDate other && Equals(other);

        public override int GetHashCode() => ((Year * 13 + Month) * 32 + Day) * 4 + (int)Precision;

        public static bool operator ==(PartialDate left, PartialDate right) => left.Equals(right);

        public static bool operator !=(PartialDate left, PartialDate right) => !left.Equals(right);

        private void RequireSet()
        {
            if (!IsSet) throw new InvalidOperationException("Date partielle absente.");
        }

        private static bool TryDigits(string text, int length, out int value)
        {
            value = 0;
            if (text.Length != length) return false;
            foreach (char c in text)
            {
                if (c < '0' || c > '9') return false;
                value = value * 10 + (c - '0');
            }

            return true;
        }
    }
}
