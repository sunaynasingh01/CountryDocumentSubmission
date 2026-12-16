using System.Security.Claims;
using CountryDocument.Api.Authorization;
using Xunit;
namespace CountryDocument.Api.Tests.Authorization;
public class AuthorizationRuleTests
{
 [Fact] public void UserId_IsReadFromAuthenticatedNameIdentifierClaim() { var identity=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"42"),new Claim(ClaimTypes.Role,"Editor")},"Test"); var principal=new ClaimsPrincipal(identity); Assert.Equal(42,principal.GetUserId()); }
 [Fact] public void MissingOrInvalidUserId_ReturnsZero() { var identity=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,"not-an-id")},"Test"); Assert.Equal(0,new ClaimsPrincipal(identity).GetUserId()); }
}
