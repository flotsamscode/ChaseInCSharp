using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChaseInCSharp
{
    internal class Utils
    {
        internal class LongCounter
        {
            public long counter;

            public LongCounter()
            {
                counter = 0;
            }
        }

        public static double Mean(long divisor, long denominator)
        {
            return (double)divisor / (double)denominator;
        }

        public static double Mean(List<long> data)
        {
            int denominator = data.Count;
            long total = 0;

            foreach (long number in data)
            {
                total += number;
            }

            return total / denominator;
        }

        public static double Mean(long[] data)
        {
            int denominator = data.Length;
            long total = 0;

            foreach (long number in data)
            {
                total += number;
            }

            return total / denominator;
        }

        public static long Mode(List<long> data)
        {
            long mode = 0;
            long highest = 0;
            Dictionary<long, long> unique_values = new(data.Count);

            foreach (long num in data)
            {
                if (!unique_values.ContainsKey(num))
                {
                    unique_values.Add(num, 1);
                }
                else
                {
                    unique_values[num]++;
                }
            }

            unique_values.TrimExcess();

            foreach ((long key, long occurence) in unique_values)
            {
                if (occurence > highest)
                {
                    mode = key;
                }
            }

            return mode;
        }

        public static long Mode(long[] data)
        {
            long mode = 0;
            long highest = 0;
            Dictionary<long, long> unique_values = new(data.Length);

            foreach (long num in data)
            {
                if (!unique_values.ContainsKey(num))
                {
                    unique_values.Add(num, 1);
                }
                else
                {
                    unique_values[num]++;
                }
            }

            unique_values.TrimExcess();

            foreach ((long key, long occurence) in unique_values)
            {
                if (occurence > highest)
                {
                    mode = key;
                }
            }

            return mode;
        }

        public static long Median(List<long> data)
        {
            int length = data.Count;

            if (length == 1)
            {
                return data[0];
            }

            data.Sort();

            long median = 0;
            int halfway = 0;

            if (length % 2 != 0)
            {
                halfway = (int)Double.Ceiling(length / 2);
                median = data[halfway];
            }
            else
            {
                halfway = (int)(length / 2);
                median = data[halfway];
            }

            return median;
        }

        public static long Median(long[] data)
        {
            int length = data.Length;

            if (length == 1)
            {
                return data[0];
            }

            List<long> sorted = new(data);
            sorted.Sort();

            long median = 0;
            int halfway = 0;

            if (length % 2 != 0)
            {
                halfway = (int)Double.Ceiling(length / 2);
                median = data[halfway];
            }
            else
            {
                halfway = (int)(length / 2);
                median = data[halfway];
            }

            return median;
        }

        public static double Percentage(double divisor, double denominator)
        {
            return divisor / denominator * 100;
        }

        public static double Percentage(long divisor, long denominator)
        {
            return (double)divisor / (double)denominator * 100;
        }

        public static double Percentage(long divisor, double denominator)
        {
            return (double)divisor / denominator * 100;
        }

        public static double Percentage(double divisor, long denominator)
        {
            return divisor / (double)denominator * 100;
        }
    }
}
