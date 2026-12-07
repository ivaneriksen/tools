using BaseConverter.Core;

namespace BaseConverter.Tests
{
    public class SubnetProblemTests
    {
        [Theory]
        [InlineData('A')]
        [InlineData('B')]
        [InlineData('C')]
        public void Generate_AlwaysLeadsBackToBorrowedBits(char addressClass)
        {
            var rng = new Random(42);
            int classHostBits = 32 - Ipv4.GetDefaultPrefix(addressClass);

            for (int i = 0; i < 1000; i++)
            {
                SubnetProblem p = SubnetProblem.Generate(addressClass, ProblemType.Both, rng);

                Assert.Equal(addressClass, Ipv4.GetClass(p.Network));
                Assert.Equal(p.BorrowedBits, Ipv4.BitsForSubnets(p.NeededSubnets));
                Assert.Equal(p.BorrowedBits, classHostBits - Ipv4.BitsForHosts(p.NeededHosts));
                Assert.True(32 - p.Prefix >= 2);
            }
        }

        [Fact]
        public void Generate_SubnetsType_HasNoNeededHosts()
        {
            var p = SubnetProblem.Generate('C', ProblemType.Subnets, new Random(1));
            Assert.Equal(0, p.NeededHosts);
        }

        [Fact]
        public void Generate_HostsType_HasNoNeededSubnets()
        {
            var p = SubnetProblem.Generate('C', ProblemType.Hosts, new Random(1));
            Assert.Equal(0, p.NeededSubnets);
        }
    }
}