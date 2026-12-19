DELETE FROM dbo.[TopicTemplate];
SET IDENTITY_INSERT dbo.[TopicTemplate] ON;
INSERT INTO dbo.[TopicTemplate] ([Id],[Name],[ViewPath],[DisplayOrder]) VALUES (1,N'Default template',N'TopicDetails',1);
SET IDENTITY_INSERT dbo.[TopicTemplate] OFF;
