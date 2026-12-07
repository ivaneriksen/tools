using BaseConverter.Core;

namespace BaseConverter.Tests
{
    public class Ipv4Tests
    {
        [Theory]
        [InlineData("0.0.0.0")]
        [InlineData("255.255.255.255")]
        [InlineData("190.35.3.128")]
        public void ParseThenFormat_ReturnsSameAddress(string address)
        {
            Assert.Equal(address, Ipv4.Format(Ipv4.Parse(address)));
        }

        [Fact]
        public void Parse_ReturnsCorrectNumber()
        {
            Assert.Equal(3189965696u, Ipv4.Parse("190.35.3.128"));
        }

        [Fact]
        public void Format_ReturnsCorrectAddress()
        {
            Assert.Equal("255.255.255.192", Ipv4.Format(4294967232u));
        }
    }
}