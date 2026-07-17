cd Uyteck.WebAPI
dotnet ef migrations add AddUserVerificationTokensAndEmailConfirmed   --project Uyteck.Infrastructure --startup-project Uyteck.WebAPI





dotnet ef database update   
--project Uyteck.Infrastructure   
--startup-project Uyteck.WebAPI

