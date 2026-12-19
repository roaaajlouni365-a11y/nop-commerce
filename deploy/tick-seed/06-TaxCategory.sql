DELETE FROM dbo.[TaxCategory];
SET IDENTITY_INSERT dbo.[TaxCategory] ON;
INSERT INTO dbo.[TaxCategory] ([Id],[Name],[DisplayOrder]) VALUES (1,N'Books',1);
INSERT INTO dbo.[TaxCategory] ([Id],[Name],[DisplayOrder]) VALUES (2,N'Electronics & Software',5);
INSERT INTO dbo.[TaxCategory] ([Id],[Name],[DisplayOrder]) VALUES (3,N'Downloadable Products',10);
INSERT INTO dbo.[TaxCategory] ([Id],[Name],[DisplayOrder]) VALUES (4,N'Jewelry',15);
INSERT INTO dbo.[TaxCategory] ([Id],[Name],[DisplayOrder]) VALUES (5,N'Apparel',20);
SET IDENTITY_INSERT dbo.[TaxCategory] OFF;
