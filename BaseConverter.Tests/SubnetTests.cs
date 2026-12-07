using BaseConverter.Core;
using static BaseConverter.Core.Ipv4;

namespace BaseConverter.Tests
{
    public class SubnetTests
    {
        [Theory]
        [InlineData("10.250.1.1", 'A')]
        [InlineData("150.10.15.0", 'B')]
        [InlineData("192.14.2.0", 'C')]
        [InlineData("230.230.45.58", 'D')]
        [InlineData("249.240.80.78", 'E')]
        public void GetClass_ReturnsCorrectClass(string address, char expected)
        {
            Assert.Equal(expected, Ipv4.GetClass(Ipv4.Parse(address)));
        }

        [Theory]
        [InlineData('A', 8)]
        [InlineData('B', 16)]
        [InlineData('C', 24)]
        public void GetDefaultPrefix_ReturnsCorrectPrefix(char addressClass, int expected)
        {
            Assert.Equal(expected, Ipv4.GetDefaultPrefix(addressClass));
        }

        [Fact]
        public void GetDefaultPrefix_ClassD_Throws()
        {
            Assert.Throws<ArgumentException>(() => Ipv4.GetDefaultPrefix('D'));
        }

        [Theory]
        [InlineData(0, "0.0.0.0")]
        [InlineData(8, "255.0.0.0")]
        [InlineData(26, "255.255.255.192")]
        [InlineData(29, "255.255.255.248")]
        [InlineData(32, "255.255.255.255")]
        public void MaskFromPrefix_ReturnsCorrectMask(int prefix, string expected)
        {
            Assert.Equal(expected, Ipv4.Format(Ipv4.MaskFromPrefix(prefix)));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(33)]
        public void MaskFromPrefix_OutOfRange_Throws(int prefix)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Ipv4.MaskFromPrefix(prefix));
        }

        [Theory]
        [InlineData(10, 4)]
        [InlineData(16, 4)]
        [InlineData(750, 10)]
        [InlineData(2000, 11)]
        public void BitsForSubnets_ReturnsSmallestEnough(int needed, int expected)
        {
            Assert.Equal(expected, Ipv4.BitsForSubnets(needed));
        }

        [Theory]
        [InlineData(6, 3)]
        [InlineData(14, 4)]
        [InlineData(62, 6)]
        [InlineData(63, 7)]
        [InlineData(131070, 17)]
        public void BitsForHosts_ReturnsSmallestEnough(int needed, int expected)
        {
            Assert.Equal(expected, Ipv4.BitsForHosts(needed));
        }

        [Theory]
        [InlineData("190.35.0.0", 26, 15, "190.35.3.128", "190.35.3.191")]
        [InlineData("126.0.0.0", 29, 2, "126.0.0.8", "126.0.0.15")]
        [InlineData("192.70.10.0", 28, 9, "192.70.10.128", "192.70.10.143")]
        [InlineData("165.100.0.0", 26, 15, "165.100.3.128", "165.100.3.191")]
        public void GetSubnet_ReturnsCorrectRange(string network, int prefix, int n, string expectedStart, string expectedBroadcast)
        {
            Subnet subnet = Ipv4.GetSubnet(Ipv4.Parse(network), prefix, n);
            Assert.Equal(expectedStart, Ipv4.Format(subnet.Network));
            Assert.Equal(expectedBroadcast, Ipv4.Format(subnet.Broadcast));
        }
    }
}