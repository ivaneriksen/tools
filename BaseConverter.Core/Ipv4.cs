

namespace BaseConverter.Core
{
    public static class Ipv4
    {
        public record struct Subnet(uint Network, uint Broadcast);

        public static uint RandomNetwork(char addressClass, Random rng)
        {
            if (addressClass == 'A')
            {
                uint firstOctet = (uint)rng.Next(1, 127);
                uint network = firstOctet << (3 * 8);
                return network;
            }
            else if (addressClass == 'B')
            {
                uint firstOctet = (uint)rng.Next(128, 192);
                uint secondOctet = (uint)rng.Next(0, 256);
                uint network = (firstOctet << 8) + secondOctet;
                network = network << (2 * 8);
                return network;
            }
            else if (addressClass == 'C')
            {
                uint firstOctet = (uint)rng.Next(192, 224);
                uint secondOctet = (uint)rng.Next(0, 256);
                uint thirdOctet = (uint)rng.Next(0, 256);
                uint network = (firstOctet << 8) + secondOctet;
                network = (network << 8) +thirdOctet;
                network = network << 8;
                return network;
            }
            else
            {
                throw new ArgumentException($"Should be A, B or C but is [{addressClass}]");
            }
        }
        public static Subnet GetSubnet(uint network, int prefix, int n)
        {
            int hostBits = 32 - prefix;
            uint blockSize = 1u << hostBits;
            uint subnetStart = network + (uint)(n - 1) * blockSize;
            uint broadcast = subnetStart + blockSize - 1u;
            return new Subnet(subnetStart, broadcast);
        }

        public static int BitsForHosts(int needed)
        {
            int hostBits = 0;
            while (true) {
                if ( ((1 << hostBits) - 2) >= needed) return hostBits;
                hostBits++;
            }
        }

        public static int BitsForSubnets(int needed)
        {
            int subBits = 0;
            while (true)
            {
                if ( (1 << subBits) >= needed) return subBits;
                subBits++;
            }
        }

        public static uint MaskFromPrefix(int prefix)
        {
            if (prefix < 0 || prefix > 32)
            {
                throw new ArgumentOutOfRangeException(nameof(prefix), $"{prefix} is out of range.");
            }
            
            if (prefix == 0)
            {
                return 0u;
            }
            return uint.MaxValue << (32 - prefix);
        }
        public static int GetDefaultPrefix(char addressClass)
        {
            return addressClass switch
            {
                'A' => 8,
                'B' => 16,
                'C' => 24,
                _ => throw new ArgumentException($"Class {addressClass} has no default mask.")
            };
        }
        public static char GetClass(uint address)
        {
            byte firstOctet = (byte)(address >> 24);
            return firstOctet switch
            {
                <= 127 => 'A',
                <= 191 => 'B',
                <= 223 => 'C',
                <= 239 => 'D',
                _ => 'E'
            };
        }

        public static uint Parse(string s)
        {
            string[] parts = s.Split('.');
            uint result = 0;
            for (int i = 0; i < parts.Length; i++) {
                result += uint.Parse(parts[i]) << (8 * (3-i));
            }
            return result;
        }
        // TryParse for human input, returns false if invalid, otherwise returns true and sets result to the parsed value
        public static bool TryParse(string s, out uint result)
        {
            result = 0;
            string[] parts = s.Split('.');
            if (parts.Length != 4)
            {
                return false;
            }
            foreach (string part in parts)
            {
                if (!uint.TryParse(part, out uint octet) || octet > 255)
                {
                    return false;
                }
                result = (result << 8) | octet;
            }
            return true;
        }
        public static string Format(uint value)
        {
            string result = "";
            string sep = "";
            for (int i = 0; i < 4; i++)
            {
                result += sep;
                result += (value >> (8 * (3-i)) & 255).ToString();
                sep = ".";
            }

            return result;
        }
    }
}
