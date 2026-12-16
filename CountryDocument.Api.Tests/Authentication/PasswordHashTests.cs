using CountryDocument.Api.Models;
using Microsoft.AspNetCore.Identity;
using Xunit;
namespace CountryDocument.Api.Tests.Authentication;
public class PasswordHashTests
{
 [Fact] public void PasswordHasher_DoesNotStorePlainText_AndVerifiesCorrectPassword() { var user=new User { Email="test@example.com" }; var hasher=new PasswordHasher<User>(); var hash=hasher.HashPassword(user,"Demo@123"); Assert.NotEqual("Demo@123",hash); Assert.Equal(PasswordVerificationResult.Success,hasher.VerifyHashedPassword(user,hash,"Demo@123")); }
 [Fact] public void PasswordHasher_RejectsWrongPassword() { var user=new User { Email="test@example.com" }; var hasher=new PasswordHasher<User>(); var hash=hasher.HashPassword(user,"Demo@123"); Assert.Equal(PasswordVerificationResult.Failed,hasher.VerifyHashedPassword(user,hash,"WrongPassword")); }
}
