DELETE FROM dbo.[CategoryTemplate];
SET IDENTITY_INSERT dbo.[CategoryTemplate] ON;
INSERT INTO dbo.[CategoryTemplate] ([Id],[Name],[ViewPath],[DisplayOrder]) VALUES (1,N'Products in Grid or Lines',N'CategoryTemplate.ProductsInGridOrLines',1);
SET IDENTITY_INSERT dbo.[CategoryTemplate] OFF;
