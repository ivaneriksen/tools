
namespace BaseConverter.Core
{
    public enum ProblemType
    {
        Subnets,
        Hosts,
        Both,
        Cidr
    }

    public record SubnetStep(string Question, string Answer, string Hint1, string Hint2);
    public record SubnetProblem
    {
        public const bool PrivateOnly = true;
        public uint Network { get; init; }
        public ProblemType Type { get; init; }
        public int NeededSubnets { get; init; }
        public int NeededHosts { get; init; }
        public int BorrowedBits { get; init; }
        public int Prefix => Ipv4.GetDefaultPrefix(Ipv4.GetClass(Network)) + BorrowedBits;

        public static SubnetProblem Generate(char addressClass, ProblemType type, Random rng)
        {
            uint network = Ipv4.RandomNetwork(addressClass, rng);
            int classHostBits = 32 - Ipv4.GetDefaultPrefix(addressClass);
            int borrowed = rng.Next(1, (classHostBits - 2) + 1);
            int neededSubnets = rng.Next((1 << (borrowed - 1)) + 1, (1 << borrowed) + 1);
            int hostBits = classHostBits - borrowed;
            int neededHosts = rng.Next((1 << (hostBits - 1)) - 1, (1 << hostBits) - 1);
            if (type == ProblemType.Hosts)
            {
                neededSubnets = 0;
            }
            else if (type == ProblemType.Subnets)
            {
                neededHosts = 0;
            }
            else if ( type == ProblemType.Cidr)
            {
                neededHosts = 0;
                neededSubnets = 0;
                if (PrivateOnly)
                {
                    if (addressClass == 'A')
                    {
                        network = 10u << 24;
                    }
                    else if (addressClass == 'B')
                    {
                        network = (172u << 24) + (16u << 16);
                    }
                    else if (addressClass == 'C')
                    {
                        network = (192u << 24) + (168u << 16) + ((uint)rng.Next(0, 256) << 8);
                    }   
                }
            }
            return new SubnetProblem
            {
                Network = network,
                Type = type,
                NeededSubnets = neededSubnets,
                NeededHosts = neededHosts,
                BorrowedBits = borrowed
            };
        }

        public List<SubnetStep> BuildSteps(Random rng, bool includeRanges = true)
        {
            var steps = new List<SubnetStep>();
            void Add(string question, string answer, string hint1, string hint2) =>
                steps.Add(new SubnetStep(question, answer, hint1, hint2));

            // Values used by many steps
            char addressClass = Ipv4.GetClass(Network);
            int defaultPrefix = Ipv4.GetDefaultPrefix(addressClass);
            int classHostBits = 32 - defaultPrefix;
            int hostBits = 32 - Prefix;
            int totalSubnets = 1 << BorrowedBits;
            int totalHosts = 1 << hostBits;
            uint customMask = Ipv4.MaskFromPrefix(Prefix);
            string network = Ipv4.Format(Network);

            // The octet where the mask "breaks", and the block size there
            string[] octetNames = { "first", "second", "third", "fourth" };
            int octetIndex = (Prefix - 1) / 8;
            int maskOctet = (int)((customMask >> (8 * (3 - octetIndex))) & 255);
            int blockSize = 256 - maskOctet;
            string octetName = octetNames[octetIndex];

            // 1. Address class
            Add($"What is the address class of {network}?",
                addressClass.ToString(),
                $"Look at the first octet: {Network >> 24}.",
                "A = 1-126, B = 128-191, C = 192-223.");

            // 2. Default mask
            Add($"What is the default subnet mask for class {addressClass}?",
                Ipv4.Format(Ipv4.MaskFromPrefix(defaultPrefix)),
                $"Class {addressClass} uses the first {defaultPrefix} bits for the network.",
                "Each 8 network bits = 255, the rest are 0.");

            // 3. Bits
            if (Type == ProblemType.Hosts)
            {
                Add($"You need {NeededHosts} usable hosts. How many host bits do you need?",
                    hostBits.ToString(),
                    $"Find the smallest h where 2^h - 2 is at least {NeededHosts}.",
                    $"2^{hostBits - 1} - 2 = {(1 << (hostBits - 1)) - 2} is too few.");

                Add("How many bits are borrowed?",
                    BorrowedBits.ToString(),
                    $"Class {addressClass} has {classHostBits} host bits in total.",
                    $"{classHostBits} - {hostBits} = ?");
            }
            else if (Type == ProblemType.Subnets || Type == ProblemType.Both)
            {
                Add($"You need {NeededSubnets} subnets. How many bits do you borrow?",
                    BorrowedBits.ToString(),
                    $"Find the smallest s where 2^s is at least {NeededSubnets}.",
                    $"2^{BorrowedBits - 1} = {1 << (BorrowedBits - 1)} is too few.");
            }

            // 4. Custom mask
            Add("What is the custom subnet mask?",
                Ipv4.Format(customMask),
                Type == ProblemType.Cidr
                    ? $"/{Prefix} means the first {Prefix} bits are 1s."
                    : $"Default /{defaultPrefix} + {BorrowedBits} borrowed bits = /{Prefix}.",
                "Full 8 bits = 255. Leftover bits: 1=128, 2=192, 3=224, 4=240, 5=248, 6=252, 7=254.");

            if (Type == ProblemType.Cidr)
            {
                Add("How many bits are borrowed?",
                    BorrowedBits.ToString(),
                    $"The network part grew from the default prefix (/{defaultPrefix}) to the custom prefix (/{Prefix}).",
                    $"{Prefix} - {defaultPrefix} = ?");
            }
            // 5-7. Counts
            Add("What is the total number of subnets?",
                totalSubnets.ToString(),
                $"You borrowed {BorrowedBits} bits.",
                $"2^{BorrowedBits} = ?");

            Add("What is the total number of addresses per subnet?",
                totalHosts.ToString(),
                $"32 - {Prefix} = {hostBits} host bits are left.",
                $"2^{hostBits} = ?");

            Add("What is the total number of usable addresses per subnet?",
                (totalHosts - 2).ToString(),
                "Two addresses in every subnet can't be given to a device.",
                "Subtract the subnet number and the broadcast address.");

            // These are only added if includeRanges is true
            if (includeRanges && totalSubnets >= 2)
            {
                // 8. Block size (only when it differs from total host addresses)
                if (hostBits > 8)
                {
                    Add($"How much does each subnet jump in the {octetName} octet?",
                        blockSize.ToString(),
                        $"The {octetName} octet of the mask is {maskOctet}.",
                        $"256 - {maskOctet} = ?");
                }

                // 9-12. Nth subnet questions
                int RandomN() => rng.Next(2, Math.Min(totalSubnets, 16) + 1);

                int n1 = RandomN();
                var s1 = Ipv4.GetSubnet(Network, Prefix, n1);
                Add($"What is the range of the {Ordinal(n1)} subnet?",
                    $"{Ipv4.Format(s1.Network)} - {Ipv4.Format(s1.Broadcast)}",
                    $"The 1st subnet starts at {network}. Each next one is {blockSize} higher in the {octetName} octet.",
                    $"It starts at {Ipv4.Format(s1.Network)} and ends right before the next subnet.");

                int n2 = RandomN();
                var s2 = Ipv4.GetSubnet(Network, Prefix, n2);
                Add($"What is the subnet number of the {Ordinal(n2)} subnet?",
                    Ipv4.Format(s2.Network),
                    $"Start at {network} and jump {n2 - 1} blocks of {blockSize} in the {octetName} octet.",
                    $"{n2 - 1} × {blockSize} = {(n2 - 1) * blockSize}. Every 256 carries 1 into the octet before.");

                int n3 = RandomN();
                var s3 = Ipv4.GetSubnet(Network, Prefix, n3);
                Add($"What is the broadcast address of the {Ordinal(n3)} subnet?",
                    Ipv4.Format(s3.Broadcast),
                    $"The {Ordinal(n3)} subnet starts at {Ipv4.Format(s3.Network)}.",
                    "Broadcast = the last address, right before the next subnet starts.");

                int n4 = RandomN();
                var s4 = Ipv4.GetSubnet(Network, Prefix, n4);
                Add($"What are the assignable addresses of the {Ordinal(n4)} subnet?",
                    (totalHosts < 4) ? "None" : $"{Ipv4.Format(s4.Network + 1)} - {Ipv4.Format(s4.Broadcast - 1)}",
                    $"The {Ordinal(n4)} subnet is {Ipv4.Format(s4.Network)} - {Ipv4.Format(s4.Broadcast)}.",
                    "Leave out the first address (subnet number) and the last (broadcast).");
            }
            return steps;
        }

        public static bool TryFromCidr(string input, out SubnetProblem? problem, out string errorMessage)
        {
            problem = null;
            errorMessage = "";

            // 1. Must be exactly "<network>/<prefix>"
            string[] parts = input.Split('/');
            if (parts.Length != 2)
            {
                errorMessage = "Input must be in the form of <network>/<prefix>";
                return false;
            }

            // 2. The network part must be a valid IPv4 address
            if (!Ipv4.TryParse(parts[0], out uint network))
            {
                errorMessage = $"Invalid network [{parts[0]}]";
                return false;
            }

            // 3. The prefix must be a number between 0 and 32
            if (!int.TryParse(parts[1], out int prefix) || prefix < 0 || prefix > 32)
            {
                errorMessage = $"Invalid prefix [{parts[1]}]";
                return false;
            }

            // 4. Only class A, B and C can be subnetted (D is multicast, E is reserved)
            char addressClass = Ipv4.GetClass(network);
            if (!"ABC".Contains(addressClass))
            {
                errorMessage = $"{Ipv4.Format(network)} is class {addressClass}. Only class A, B and C are supported";
                return false;
            }

            // 5. Prefix must be at least the class default (0+ borrowed bits) and at most /31
            int defaultPrefix = Ipv4.GetDefaultPrefix(addressClass);
            if (prefix < defaultPrefix || prefix > 31)
            {
                errorMessage = $"Prefix must be between /{defaultPrefix} and /31 for class {addressClass}";
                return false;
            }

            // 6. The network part must be valid for the prefix (no host bits set)
            uint mask = Ipv4.MaskFromPrefix(prefix);
            uint hostPart = network & ~mask;
            if (hostPart != 0)
            {
                errorMessage = $"Network part of {Ipv4.Format(network)} is not valid for /{prefix}. Did you mean {Ipv4.Format(network & mask)}/{prefix}?";
                return false;
            }

            // 7. If all checks passed, create the SubnetProblem
            problem = new SubnetProblem
            {
                Network = network,
                Type = ProblemType.Cidr,
                NeededSubnets = 0,
                NeededHosts = 0,
                BorrowedBits = prefix - defaultPrefix
            };
            return true;
        }
        private static string Ordinal(int n)
        {
            if (n % 100 is 11 or 12 or 13) return $"{n}th";
            return (n % 10) switch
            {
                1 => $"{n}st",
                2 => $"{n}nd",
                3 => $"{n}rd",
                _ => $"{n}th"
            };
        }

        public static char RandomClass(Random rng) => "ABC"[rng.Next(3)];
        public static ProblemType RandomType(Random rng) => (ProblemType)rng.Next(Enum.GetValues<ProblemType>().Length);

        public static bool IsCorrect(string input, string answer)
        {
            string i = Normalize(input);
            string a = Normalize(answer);
            if (a == "none" || a == "a" || a == "b" || a == "c")
            {
                if (i == "0") i = "none";
                if (i == "1") i = "a";
                if (i == "2") i = "b";
                if (i == "3") i = "c";
            }
            
            return i == a;
        }

        private static string Normalize(string s) => s.ToLowerInvariant().Replace(" ", "").Replace("to", "-").Replace(",", "");

    }
}
