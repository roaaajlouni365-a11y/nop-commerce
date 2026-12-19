DELETE FROM dbo.[Language];
SET IDENTITY_INSERT dbo.[Language] ON;
INSERT INTO dbo.[Language] ([Id],[Name],[LanguageCulture],[UniqueSeoCode],[FlagImageFileName],[Rtl],[LimitedToStores],[DefaultCurrencyId],[Published],[DisplayOrder]) VALUES (1,N'English',N'en-US',N'en',N'us.png',0,0,0,1,0);
INSERT INTO dbo.[Language] ([Id],[Name],[LanguageCulture],[UniqueSeoCode],[FlagImageFileName],[Rtl],[LimitedToStores],[DefaultCurrencyId],[Published],[DisplayOrder]) VALUES (2,N'العربية',N'ar-JO',N'ar',N'jo.png',1,0,0,1,1);
SET IDENTITY_INSERT dbo.[Language] OFF;
