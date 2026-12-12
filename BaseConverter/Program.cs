namespace BaseConverter.Core
{
    class Program
    {
        static void Main(string[] args)
        {


            string[] tests =
            {
                "2001:db8::1",
                "::1",
                "2001:db8::",
                "::",
                "2001:0db8:0000:0000:0000:0000:0000:0001",
                "2001:db8::1::5",
                "2001:xyz::1",
                "1:2:3",

                // Some tricky cases
                "2001:::1",           // three colons
                "1::2:",              // single colon at the end
                "1:2:3:4:5:6:7:",     // trailing colon, no ::
                "1:2:3:4::5:6:7:8",   // :: plus 8 groups
                "12345::1",           // group too long
            };

            foreach (string test in tests)
            {
                try
                {
                    var result = Ipv6Formatter.Format(test);
                    Console.WriteLine($"{test,-45} < {result.ShortAddress, -36} : {result.FullAddress, 36} >");
                }
                catch (ArgumentException ex)
                {
                    Console.WriteLine($"{test,-45} < ERROR: {ex.Message, -71} >");
                }
            }

            string[] groupDigits_test =
            {
                "10101010101",
                "1111",
                "0001",
                "11111",
                "111"
            };
            foreach (string test in groupDigits_test)
            {
                Console.WriteLine(Converter.GroupDigits(test));
            }

            Console.WriteLine("---IPV4---");
            string[] ipv4Test =
            {
                "192.10.10.1",
                "192.192.192.1",
                "1.0.0.0"
            };
            foreach (string test in ipv4Test)
            {
                uint uintRes = Ipv4.Parse(test);
                Console.WriteLine(": " + uintRes);
                string stringRes = Ipv4.Format(uintRes);
                Console.WriteLine(stringRes);
            }

            Console.WriteLine("---Random Problems---");
            Random rng = new Random();
            const int total = 100_000;
            Dictionary<int, int> counts = new Dictionary<int, int>();

            for (int i = 0; i < total; i++)
            {
                SubnetProblem problem = SubnetProblem.Generate(SubnetProblem.RandomClass(rng), ProblemType.Cidr, rng);
                counts[problem.Prefix] = counts.GetValueOrDefault(problem.Prefix) + 1;
            }
            bool showIndividualPercentages = false;
            if (showIndividualPercentages)
            {
                foreach (var kvp in counts.OrderBy(k => k.Key))
                {
                    Console.WriteLine($"/{kvp.Key}: {kvp.Value,5} ({kvp.Value * 100.0 / total:F1}%)");
                }
            }
            // Check that /9-/16 come up about equally often
            var high = counts.Where(k => k.Key >= 9 && k.Key <= 16).Select(k => k.Value).ToList();
            int min = high.Min();
            int max = high.Max();
            double average = high.Average();
            bool even = max - min < average * 0.10;

            Console.WriteLine();
            Console.WriteLine($"/9-/16: min {min}, max {max}, average {average:F0} ->\t {(even ? "Even" : "Uneven")}");

            // Check that /17-/24 come up about equally often
            high = counts.Where(k => k.Key >= 17 && k.Key <= 24).Select(k => k.Value).ToList();
            min = high.Min();
            max = high.Max();
            average = high.Average();
            even = max - min < average * 0.10;

            Console.WriteLine($"/17-/24: min {min}, max {max}, average {average:F0} ->\t {(even ? "Even" : "Uneven")}");

            // Check that /25-/30 come up about equally often
            high = counts.Where(k => k.Key >= 25 && k.Key <= 30).Select(k => k.Value).ToList();
            min = high.Min();
            max = high.Max();
            average = high.Average();
            even = max - min < average * 0.10;

            Console.WriteLine($"/25-/30: min {min}, max {max}, average {average:F0} ->\t {(even ? "Even" : "Uneven")}");
        }
    }
}