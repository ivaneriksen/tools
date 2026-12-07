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

        }
    }
}