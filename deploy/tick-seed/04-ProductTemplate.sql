DELETE FROM dbo.[ProductTemplate];
SET IDENTITY_INSERT dbo.[ProductTemplate] ON;
INSERT INTO dbo.[ProductTemplate] ([Id],[Name],[ViewPath],[DisplayOrder],[IgnoredProductTypes]) VALUES (1,N'Simple product',N'ProductTemplate.Simple',10,N'10');
INSERT INTO dbo.[ProductTemplate] ([Id],[Name],[ViewPath],[DisplayOrder],[IgnoredProductTypes]) VALUES (2,N'Grouped product (with variants)',N'ProductTemplate.Grouped',100,N'5');
SET IDENTITY_INSERT dbo.[ProductTemplate] OFF;
