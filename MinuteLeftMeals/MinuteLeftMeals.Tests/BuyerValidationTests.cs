using System.ComponentModel.DataAnnotations;
using MinuteLeftMeals.Models;
using Xunit;

namespace MinuteLeftMeals.Tests
{
    public class BuyerValidationTests
    {
        [Theory]
        [InlineData("1234567890", true)]
        [InlineData("0123456789", true)]
        [InlineData("123456789", false)]
        [InlineData("12345678901", false)]
        [InlineData("123-456-7890", false)]
        [InlineData("abcdefghij", false)]
        public void PhoneNumber_Validation_Works(string phone, bool isValid)
        {
            var buyer = new Buyer
            {
                UserId = "u1",
                PhoneNumber = phone
            };
            var ctx = new ValidationContext(buyer);
            var results = new List<ValidationResult>();
            var valid = Validator.TryValidateObject(buyer, ctx, results, validateAllProperties: true);
            Assert.Equal(isValid, valid);
        }
    }
}
