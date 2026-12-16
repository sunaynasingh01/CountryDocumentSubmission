using CountryDocument.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace CountryDocument.Api.Data;
public static class DbInitializer
{
 public static void Initialize(ApplicationDbContext context, IPasswordHasher<User> hasher)
 {
  context.Database.Migrate();
  if (!context.Countries.Any()) { var india = new Country { Name="India", Code="IN" }; var australia = new Country { Name="Australia", Code="AU" }; context.Countries.AddRange(india,australia); context.SaveChanges(); }
  var countries = context.Countries.ToDictionary(c=>c.Code);
  SeedUser(context,hasher,"India Editor","india.editor@example.com","Editor",countries["IN"].Id);
  SeedUser(context,hasher,"India Reviewer","india.reviewer@example.com","Reviewer",countries["IN"].Id);
  SeedUser(context,hasher,"Australia Editor","australia.editor@example.com","Editor",countries["AU"].Id);
  SeedUser(context,hasher,"Australia Reviewer","australia.reviewer@example.com","Reviewer",countries["AU"].Id);
  context.SaveChanges();
 }
 private static void SeedUser(ApplicationDbContext db, IPasswordHasher<User> hasher,string name,string email,string role,int countryId)
 {
  var user=db.Users.SingleOrDefault(u=>u.Email==email); if(user==null){ user=new User { FullName=name,Email=email,Role=role,CountryId=countryId,IsActive=true }; user.PasswordHash=hasher.HashPassword(user,"Demo@123"); db.Users.Add(user); } else if(string.IsNullOrWhiteSpace(user.PasswordHash)){ user.PasswordHash=hasher.HashPassword(user,"Demo@123"); }
 }
}
