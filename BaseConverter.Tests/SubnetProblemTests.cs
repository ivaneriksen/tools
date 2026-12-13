using BaseConverter.Core;

namespace BaseConverter.Tests
{
    public class SubnetProblemTests
    {
        [Theory]
        [InlineData("2", "B", true)]      // numpad 2 = class B
        [InlineData("1", "B", false)]     // numpad 1 = class A, not B
        [InlineData("b", "B", true)]      // letters still work
        [InlineData("2", "2", true)]      // number answers are untouched
        [InlineData("0", "None", true)]   // numpad 0 = None (/31)
        [InlineData("0", "0", true)]      // usable hosts 0 still works
        [InlineData(" 10.0.0.0 to 10.0.3.255", "10.0.0.0 - 10.0.3.255", true)] // spaces and "to"
        public void IsCorrect_HandlesNumpadAndFormatting(string input, string answer, bool expected)
        {
            Assert.Equal(expected, SubnetProblem.IsCorrect(input, answer));
        }

        [Theory]
        [InlineData("172.16.0.0/22", 22)]
        [InlineData("192.168.10.0/27", 27)]
        [InlineData("10.0.0.0/19", 19)]
        [InlineData("172.16.0.0/16", 16)]   // 0 borrowed bits
        [InlineData("192.168.10.0/31", 31)] // router link
        public void TryFromCidr_ValidInput_ReturnsCidrProblem(string input, int expectedPrefix)
        {
            bool ok = SubnetProblem.TryFromCidr(input, out SubnetProblem? problem, out string error);

            Assert.True(ok, error);
            Assert.NotNull(problem);
            Assert.Equal(ProblemType.Cidr, problem.Type);
            Assert.Equal(expectedPrefix, problem.Prefix);
        }

        [Theory]
        [InlineData("172.16.0.0")]       // no prefix
        [InlineData("300.1.1.0/24")]     // invalid IP
        [InlineData("10.0.0.0/abc")]     // prefix not a number
        [InlineData("230.0.0.0/24")]     // class D
        [InlineData("10.0.0.0/7")]       // below class default
        [InlineData("192.168.1.0/32")]   // above /31
        [InlineData("192.168.1.70/26")]  // host bits set
        public void TryFromCidr_InvalidInput_ReturnsFalseWithMessage(string input)
        {
            bool ok = SubnetProblem.TryFromCidr(input, out SubnetProblem? problem, out string error);

            Assert.False(ok);
            Assert.Null(problem);
            Assert.NotEmpty(error);
        }

        [Theory]
        [InlineData('A')]
        [InlineData('B')]
        [InlineData('C')]
        [InlineData('a')]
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