CREATE TABLE [dbo].[audit_entries] (
    [id] int NOT NULL,
    [at] datetime2 NOT NULL,
    [actor] nvarchar(max) NOT NULL,
    [actor_role] nvarchar(64) NULL,
    [action] nvarchar(max) NOT NULL,
    [entity_kind] nvarchar(64) NOT NULL,
    [entity_id] int NULL,
    [entity_label] nvarchar(max) NOT NULL,
    [description] nvarchar(max) NOT NULL,
    [reason] nvarchar(max) NULL,
    [before] nvarchar(max) NULL,
    [after] nvarchar(max) NULL,
    [property_id] int NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_audit_entries] PRIMARY KEY ([id])
);
GO


CREATE TABLE [dbo].[cash_categories] (
    [id] int NOT NULL,
    [name] nvarchar(max) NOT NULL,
    [direction] nvarchar(64) NOT NULL,
    [icon] nvarchar(max) NOT NULL,
    [color_hex] nvarchar(max) NOT NULL,
    [is_system] bit NOT NULL,
    [is_archived] bit NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_cash_categories] PRIMARY KEY ([id])
);
GO


CREATE TABLE [dbo].[notifications] (
    [id] int NOT NULL,
    [type] nvarchar(64) NOT NULL,
    [severity] nvarchar(64) NOT NULL,
    [title] nvarchar(max) NOT NULL,
    [message] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [is_read] bit NOT NULL,
    [is_handled] bit NOT NULL,
    [handled_at] datetime2 NULL,
    [handled_by] nvarchar(max) NULL,
    [target_kind] nvarchar(64) NULL,
    [target_id] int NULL,
    [property_id] int NULL,
    [dedup_key] nvarchar(max) NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_notifications] PRIMARY KEY ([id])
);
GO


CREATE TABLE [dbo].[tenants] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [full_name] nvarchar(max) NOT NULL,
    [phone] nvarchar(max) NOT NULL,
    [email] nvarchar(max) NULL,
    [date_of_birth] date NULL,
    [gender] nvarchar(64) NOT NULL,
    [id_type] nvarchar(64) NOT NULL,
    [id_number] nvarchar(max) NULL,
    [id_issued_on] date NULL,
    [id_issued_place] nvarchar(max) NULL,
    [permanent_address] nvarchar(max) NULL,
    [contact_address] nvarchar(max) NULL,
    [occupation] nvarchar(max) NULL,
    [emergency_contact_name] nvarchar(max) NULL,
    [emergency_contact_phone] nvarchar(max) NULL,
    [id_front_image] nvarchar(max) NULL,
    [id_back_image] nvarchar(max) NULL,
    [verification] nvarchar(64) NOT NULL,
    [verified_at] datetime2 NULL,
    [verified_by] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [note] nvarchar(max) NULL,
    [is_archived] bit NOT NULL,
    [vehicles] nvarchar(max) NOT NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_tenants] PRIMARY KEY ([id])
);
GO


CREATE TABLE [dbo].[users] (
    [id] int NOT NULL,
    [full_name] nvarchar(max) NOT NULL,
    [email] nvarchar(320) NOT NULL,
    [phone] nvarchar(max) NOT NULL,
    [title] nvarchar(max) NOT NULL,
    [role] nvarchar(64) NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [allowed_property_ids] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [last_login_at] datetime2 NULL,
    [avatar_hex] nvarchar(max) NOT NULL,
    [password_hash] nvarchar(512) NOT NULL DEFAULT (N''),
    [password_changed_at] datetime2 NULL,
    [failed_login_attempts] int NOT NULL DEFAULT ((0)),
    [locked_until] datetime2 NULL,
    [password_reset_code] nvarchar(20) NULL,
    [password_reset_expires_at] datetime2 NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_users] PRIMARY KEY ([id])
);
GO


CREATE TABLE [dbo].[workspace] (
    [id] int NOT NULL,
    [schema_version] int NOT NULL,
    [revision] bigint NOT NULL,
    [seeded_at] datetime2 NOT NULL,
    [settings] nvarchar(max) NOT NULL,
    [permissions] nvarchar(max) NOT NULL,
    [counters] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_workspace] PRIMARY KEY ([id])
);
GO


CREATE TABLE [dbo].[ai_conversations] (
    [id] int NOT NULL,
    [user_id] int NOT NULL,
    [title] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [messages] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_ai_conversations] PRIMARY KEY ([id]),
    CONSTRAINT [FK_ai_conversations_users_user_id] FOREIGN KEY ([user_id]) REFERENCES [dbo].[users] ([id])
);
GO


CREATE TABLE [dbo].[properties] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [name] nvarchar(max) NOT NULL,
    [address_line] nvarchar(max) NOT NULL,
    [ward] nvarchar(max) NOT NULL,
    [province] nvarchar(max) NOT NULL,
    [description] nvarchar(max) NULL,
    [status] nvarchar(64) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [opened_on] date NULL,
    [manager_user_id] int NULL,
    [accent_hex] nvarchar(max) NOT NULL,
    [hotline_phone] nvarchar(max) NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_properties] PRIMARY KEY ([id]),
    CONSTRAINT [FK_properties_users_manager_user_id] FOREIGN KEY ([manager_user_id]) REFERENCES [dbo].[users] ([id])
);
GO


CREATE TABLE [dbo].[billing_periods] (
    [id] int NOT NULL,
    [property_id] int NOT NULL,
    [period] date NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [locked_at] datetime2 NULL,
    [locked_by] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_billing_periods] PRIMARY KEY ([id]),
    CONSTRAINT [FK_billing_periods_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id])
);
GO


CREATE TABLE [dbo].[floors] (
    [id] int NOT NULL,
    [property_id] int NOT NULL,
    [name] nvarchar(max) NOT NULL,
    [level] int NOT NULL,
    [note] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_floors] PRIMARY KEY ([id]),
    CONSTRAINT [FK_floors_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id])
);
GO


CREATE TABLE [dbo].[tariffs] (
    [id] int NOT NULL,
    [property_id] int NOT NULL,
    [effective_from] date NOT NULL,
    [prices] nvarchar(max) NOT NULL,
    [invoice_day] int NOT NULL,
    [note] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [created_by] nvarchar(max) NOT NULL,
    [is_cancelled] bit NOT NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_tariffs] PRIMARY KEY ([id]),
    CONSTRAINT [FK_tariffs_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id])
);
GO


CREATE TABLE [dbo].[rooms] (
    [id] int NOT NULL,
    [property_id] int NOT NULL,
    [floor_id] int NULL,
    [code] nvarchar(128) NOT NULL,
    [name] nvarchar(max) NOT NULL,
    [type] nvarchar(64) NOT NULL,
    [area] decimal(20,4) NOT NULL,
    [capacity] int NOT NULL,
    [position] nvarchar(max) NULL,
    [monthly_rent] decimal(20,4) NOT NULL,
    [deposit] decimal(20,4) NOT NULL,
    [inherit_tariff] bit NOT NULL,
    [custom_tariff] nvarchar(max) NULL,
    [amenities] nvarchar(max) NOT NULL,
    [custom_amenities] nvarchar(max) NOT NULL,
    [info_notes] nvarchar(max) NOT NULL,
    [description] nvarchar(max) NULL,
    [note] nvarchar(max) NULL,
    [images] nvarchar(max) NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [status_note] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [price_history] nvarchar(max) NOT NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_rooms] PRIMARY KEY ([id]),
    CONSTRAINT [FK_rooms_floors_floor_id] FOREIGN KEY ([floor_id]) REFERENCES [dbo].[floors] ([id]),
    CONSTRAINT [FK_rooms_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id])
);
GO


CREATE TABLE [dbo].[assets] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [name] nvarchar(max) NOT NULL,
    [category] nvarchar(64) NOT NULL,
    [property_id] int NOT NULL,
    [room_id] int NULL,
    [brand] nvarchar(max) NULL,
    [serial_number] nvarchar(max) NULL,
    [purchase_date] date NOT NULL,
    [purchase_value] decimal(20,4) NOT NULL,
    [condition] nvarchar(64) NOT NULL,
    [warranty_until] date NULL,
    [maintenance_interval_months] int NOT NULL,
    [next_maintenance_date] date NULL,
    [note] nvarchar(max) NULL,
    [history] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_assets] PRIMARY KEY ([id]),
    CONSTRAINT [FK_assets_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id]),
    CONSTRAINT [FK_assets_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id])
);
GO


CREATE TABLE [dbo].[contracts] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [tenant_id] int NOT NULL,
    [room_id] int NOT NULL,
    [property_id] int NOT NULL,
    [occupancy_id] int NULL,
    [status] nvarchar(64) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [created_by] nvarchar(max) NOT NULL,
    [signed_on] date NULL,
    [activated_on] date NULL,
    [terminated_on] date NULL,
    [termination_reason] nvarchar(max) NULL,
    [terms] nvarchar(max) NOT NULL,
    [versions] nvarchar(max) NOT NULL,
    [files] nvarchar(max) NOT NULL,
    [previous_contract_id] int NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_contracts] PRIMARY KEY ([id]),
    CONSTRAINT [FK_contracts_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id]),
    CONSTRAINT [FK_contracts_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id]),
    CONSTRAINT [FK_contracts_tenants_tenant_id] FOREIGN KEY ([tenant_id]) REFERENCES [dbo].[tenants] ([id])
);
GO


CREATE TABLE [dbo].[meters] (
    [id] int NOT NULL,
    [room_id] int NOT NULL,
    [kind] nvarchar(64) NOT NULL,
    [serial_number] nvarchar(max) NOT NULL,
    [installed_on] date NOT NULL,
    [initial_reading] decimal(20,4) NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [removed_on] date NULL,
    [final_reading] decimal(20,4) NULL,
    [replace_reason] nvarchar(max) NULL,
    [replaced_by_meter_id] int NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_meters] PRIMARY KEY ([id]),
    CONSTRAINT [FK_meters_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id])
);
GO


CREATE TABLE [dbo].[payments] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [tenant_id] int NOT NULL,
    [room_id] int NULL,
    [property_id] int NULL,
    [received_at] datetime2 NOT NULL,
    [amount] decimal(20,4) NOT NULL,
    [method] nvarchar(64) NOT NULL,
    [reference] nvarchar(max) NULL,
    [note] nvarchar(max) NULL,
    [recorded_by] nvarchar(max) NOT NULL,
    [recorded_at] datetime2 NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [voided_at] datetime2 NULL,
    [voided_by] nvarchar(max) NULL,
    [void_reason] nvarchar(max) NULL,
    [allocations] nvarchar(max) NOT NULL,
    [idempotency_key] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_payments] PRIMARY KEY ([id]),
    CONSTRAINT [FK_payments_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id]),
    CONSTRAINT [FK_payments_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id]),
    CONSTRAINT [FK_payments_tenants_tenant_id] FOREIGN KEY ([tenant_id]) REFERENCES [dbo].[tenants] ([id])
);
GO


CREATE TABLE [dbo].[reservations] (
    [id] int NOT NULL,
    [room_id] int NOT NULL,
    [contact_name] nvarchar(max) NOT NULL,
    [phone] nvarchar(max) NOT NULL,
    [expected_move_in] date NOT NULL,
    [hold_until] date NOT NULL,
    [hold_amount] decimal(20,4) NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [note] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [tenant_id] int NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_reservations] PRIMARY KEY ([id]),
    CONSTRAINT [FK_reservations_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id]),
    CONSTRAINT [FK_reservations_tenants_tenant_id] FOREIGN KEY ([tenant_id]) REFERENCES [dbo].[tenants] ([id])
);
GO


CREATE TABLE [dbo].[tickets] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [title] nvarchar(max) NOT NULL,
    [description] nvarchar(max) NOT NULL,
    [category] nvarchar(64) NOT NULL,
    [priority] nvarchar(64) NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [property_id] int NULL,
    [room_id] int NULL,
    [reporter_tenant_id] int NULL,
    [reporter_name] nvarchar(max) NOT NULL,
    [reported_by_staff] bit NOT NULL,
    [assignee_user_id] int NULL,
    [reported_at] datetime2 NOT NULL,
    [sla_due_at] datetime2 NOT NULL,
    [acknowledged_at] datetime2 NULL,
    [resolved_at] datetime2 NULL,
    [closed_at] datetime2 NULL,
    [estimated_cost] decimal(20,4) NULL,
    [actual_cost] decimal(20,4) NULL,
    [cash_entry_id] int NULL,
    [images] nvarchar(max) NOT NULL,
    [messages] nvarchar(max) NOT NULL,
    [events] nvarchar(max) NOT NULL,
    [reopen_count] int NOT NULL,
    [resolution_note] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_tickets] PRIMARY KEY ([id]),
    CONSTRAINT [FK_tickets_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id]),
    CONSTRAINT [FK_tickets_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id]),
    CONSTRAINT [FK_tickets_tenants_reporter_tenant_id] FOREIGN KEY ([reporter_tenant_id]) REFERENCES [dbo].[tenants] ([id]),
    CONSTRAINT [FK_tickets_users_assignee_user_id] FOREIGN KEY ([assignee_user_id]) REFERENCES [dbo].[users] ([id])
);
GO


CREATE TABLE [dbo].[occupancies] (
    [id] int NOT NULL,
    [room_id] int NOT NULL,
    [tenant_id] int NOT NULL,
    [contract_id] int NULL,
    [check_in_date] date NOT NULL,
    [check_out_date] date NULL,
    [status] nvarchar(64) NOT NULL,
    [end_reason] nvarchar(64) NULL,
    [transferred_from_id] int NULL,
    [transferred_to_id] int NULL,
    [co_residents] nvarchar(max) NOT NULL,
    [check_in_handover] nvarchar(max) NULL,
    [check_out_handover] nvarchar(max) NULL,
    [fee_quantities] nvarchar(max) NOT NULL,
    [note] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_occupancies] PRIMARY KEY ([id]),
    CONSTRAINT [FK_occupancies_contracts_contract_id] FOREIGN KEY ([contract_id]) REFERENCES [dbo].[contracts] ([id]),
    CONSTRAINT [FK_occupancies_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id]),
    CONSTRAINT [FK_occupancies_tenants_tenant_id] FOREIGN KEY ([tenant_id]) REFERENCES [dbo].[tenants] ([id])
);
GO


CREATE TABLE [dbo].[readings] (
    [id] int NOT NULL,
    [meter_id] int NOT NULL,
    [room_id] int NOT NULL,
    [kind] nvarchar(64) NOT NULL,
    [period] date NOT NULL,
    [previous_value] decimal(20,4) NOT NULL,
    [current_value] decimal(20,4) NOT NULL,
    [carried_consumption] decimal(20,4) NOT NULL,
    [reading_date] date NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [note] nvarchar(max) NULL,
    [recorded_by] nvarchar(max) NOT NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [revisions] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_readings] PRIMARY KEY ([id]),
    CONSTRAINT [FK_readings_meters_meter_id] FOREIGN KEY ([meter_id]) REFERENCES [dbo].[meters] ([id]),
    CONSTRAINT [FK_readings_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id])
);
GO


CREATE TABLE [dbo].[cash_entries] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [direction] nvarchar(64) NOT NULL,
    [category_id] int NOT NULL,
    [amount] decimal(20,4) NOT NULL,
    [date] date NOT NULL,
    [property_id] int NULL,
    [room_id] int NULL,
    [description] nvarchar(max) NOT NULL,
    [method] nvarchar(64) NOT NULL,
    [counterparty] nvarchar(max) NULL,
    [reference] nvarchar(max) NULL,
    [recorded_by] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [ticket_id] int NULL,
    [is_voided] bit NOT NULL,
    [void_reason] nvarchar(max) NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_cash_entries] PRIMARY KEY ([id]),
    CONSTRAINT [FK_cash_entries_cash_categories_category_id] FOREIGN KEY ([category_id]) REFERENCES [dbo].[cash_categories] ([id]),
    CONSTRAINT [FK_cash_entries_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id]),
    CONSTRAINT [FK_cash_entries_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id]),
    CONSTRAINT [FK_cash_entries_tickets_ticket_id] FOREIGN KEY ([ticket_id]) REFERENCES [dbo].[tickets] ([id])
);
GO


CREATE TABLE [dbo].[invoices] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [property_id] int NOT NULL,
    [room_id] int NOT NULL,
    [tenant_id] int NOT NULL,
    [occupancy_id] int NOT NULL,
    [contract_id] int NULL,
    [period] date NOT NULL,
    [issue_date] date NOT NULL,
    [due_date] date NOT NULL,
    [status] nvarchar(64) NOT NULL,
    [items] nvarchar(max) NOT NULL,
    [adjustments] nvarchar(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [created_by] nvarchar(max) NOT NULL,
    [issued_at] datetime2 NULL,
    [cancelled_at] datetime2 NULL,
    [cancelled_by] nvarchar(max) NULL,
    [cancel_reason] nvarchar(max) NULL,
    [last_reminder_at] datetime2 NULL,
    [reminder_count] int NOT NULL,
    [is_settlement] bit NOT NULL,
    [note] nvarchar(max) NULL,
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_invoices] PRIMARY KEY ([id]),
    CONSTRAINT [FK_invoices_contracts_contract_id] FOREIGN KEY ([contract_id]) REFERENCES [dbo].[contracts] ([id]),
    CONSTRAINT [FK_invoices_occupancies_occupancy_id] FOREIGN KEY ([occupancy_id]) REFERENCES [dbo].[occupancies] ([id]),
    CONSTRAINT [FK_invoices_properties_property_id] FOREIGN KEY ([property_id]) REFERENCES [dbo].[properties] ([id]),
    CONSTRAINT [FK_invoices_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id]),
    CONSTRAINT [FK_invoices_tenants_tenant_id] FOREIGN KEY ([tenant_id]) REFERENCES [dbo].[tenants] ([id])
);
GO


CREATE TABLE [dbo].[deposits] (
    [id] int NOT NULL,
    [code] nvarchar(128) NOT NULL,
    [tenant_id] int NOT NULL,
    [room_id] int NOT NULL,
    [contract_id] int NULL,
    [occupancy_id] int NOT NULL,
    [type] nvarchar(64) NOT NULL,
    [amount] decimal(20,4) NOT NULL,
    [date] datetime2 NOT NULL,
    [method] nvarchar(64) NULL,
    [note] nvarchar(max) NULL,
    [recorded_by] nvarchar(max) NOT NULL,
    [related_invoice_id] int NULL,
    [related_payment_id] int NULL,
    [is_voided] bit NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_deposits] PRIMARY KEY ([id]),
    CONSTRAINT [FK_deposits_contracts_contract_id] FOREIGN KEY ([contract_id]) REFERENCES [dbo].[contracts] ([id]),
    CONSTRAINT [FK_deposits_invoices_related_invoice_id] FOREIGN KEY ([related_invoice_id]) REFERENCES [dbo].[invoices] ([id]),
    CONSTRAINT [FK_deposits_occupancies_occupancy_id] FOREIGN KEY ([occupancy_id]) REFERENCES [dbo].[occupancies] ([id]),
    CONSTRAINT [FK_deposits_payments_related_payment_id] FOREIGN KEY ([related_payment_id]) REFERENCES [dbo].[payments] ([id]),
    CONSTRAINT [FK_deposits_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id]),
    CONSTRAINT [FK_deposits_tenants_tenant_id] FOREIGN KEY ([tenant_id]) REFERENCES [dbo].[tenants] ([id])
);
GO


CREATE TABLE [dbo].[room_photos] (
    [id] int NOT NULL,
    [room_id] int NOT NULL,
    [sort_order] int NOT NULL,
    [is_cover] bit NOT NULL,
    [file_name] nvarchar(max) NOT NULL,
    [content_type] nvarchar(max) NOT NULL,
    [width] int NOT NULL,
    [height] int NOT NULL,
    [thumbnail] varbinary(max) NOT NULL,
    [content] varbinary(max) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    [updated_at] datetime2 NOT NULL DEFAULT (SYSDATETIME()),
    CONSTRAINT [PK_room_photos] PRIMARY KEY ([id]),
    CONSTRAINT [FK_room_photos_rooms_room_id] FOREIGN KEY ([room_id]) REFERENCES [dbo].[rooms] ([id])
);
GO


CREATE INDEX [IX_ai_conversations_updated_at] ON [dbo].[ai_conversations] ([updated_at]);
GO


CREATE INDEX [IX_ai_conversations_user_id] ON [dbo].[ai_conversations] ([user_id]);
GO


CREATE INDEX [IX_assets_property_id] ON [dbo].[assets] ([property_id]);
GO


CREATE INDEX [IX_assets_room_id] ON [dbo].[assets] ([room_id]);
GO


CREATE INDEX [IX_assets_updated_at] ON [dbo].[assets] ([updated_at]);
GO


CREATE INDEX [IX_audit_entries_updated_at] ON [dbo].[audit_entries] ([updated_at]);
GO


CREATE UNIQUE INDEX [IX_billing_periods_property_id_period] ON [dbo].[billing_periods] ([property_id], [period]);
GO


CREATE INDEX [IX_billing_periods_updated_at] ON [dbo].[billing_periods] ([updated_at]);
GO


CREATE INDEX [IX_cash_categories_updated_at] ON [dbo].[cash_categories] ([updated_at]);
GO


CREATE INDEX [IX_cash_entries_category_id] ON [dbo].[cash_entries] ([category_id]);
GO


CREATE INDEX [IX_cash_entries_property_id] ON [dbo].[cash_entries] ([property_id]);
GO


CREATE INDEX [IX_cash_entries_room_id] ON [dbo].[cash_entries] ([room_id]);
GO


CREATE INDEX [IX_cash_entries_ticket_id] ON [dbo].[cash_entries] ([ticket_id]);
GO


CREATE INDEX [IX_cash_entries_updated_at] ON [dbo].[cash_entries] ([updated_at]);
GO


CREATE INDEX [IX_contracts_property_id] ON [dbo].[contracts] ([property_id]);
GO


CREATE INDEX [IX_contracts_room_id] ON [dbo].[contracts] ([room_id]);
GO


CREATE INDEX [IX_contracts_tenant_id] ON [dbo].[contracts] ([tenant_id]);
GO


CREATE INDEX [IX_contracts_updated_at] ON [dbo].[contracts] ([updated_at]);
GO


CREATE INDEX [IX_deposits_contract_id] ON [dbo].[deposits] ([contract_id]);
GO


CREATE INDEX [IX_deposits_occupancy_id] ON [dbo].[deposits] ([occupancy_id]);
GO


CREATE INDEX [IX_deposits_related_invoice_id] ON [dbo].[deposits] ([related_invoice_id]);
GO


CREATE INDEX [IX_deposits_related_payment_id] ON [dbo].[deposits] ([related_payment_id]);
GO


CREATE INDEX [IX_deposits_room_id] ON [dbo].[deposits] ([room_id]);
GO


CREATE INDEX [IX_deposits_tenant_id] ON [dbo].[deposits] ([tenant_id]);
GO


CREATE INDEX [IX_deposits_updated_at] ON [dbo].[deposits] ([updated_at]);
GO


CREATE INDEX [IX_floors_property_id] ON [dbo].[floors] ([property_id]);
GO


CREATE INDEX [IX_floors_updated_at] ON [dbo].[floors] ([updated_at]);
GO


CREATE UNIQUE INDEX [IX_invoices_code] ON [dbo].[invoices] ([code]);
GO


CREATE INDEX [IX_invoices_contract_id] ON [dbo].[invoices] ([contract_id]);
GO


CREATE INDEX [IX_invoices_occupancy_id] ON [dbo].[invoices] ([occupancy_id]);
GO


CREATE INDEX [IX_invoices_property_id] ON [dbo].[invoices] ([property_id]);
GO


CREATE INDEX [IX_invoices_room_id] ON [dbo].[invoices] ([room_id]);
GO


CREATE INDEX [IX_invoices_tenant_id] ON [dbo].[invoices] ([tenant_id]);
GO


CREATE INDEX [IX_invoices_updated_at] ON [dbo].[invoices] ([updated_at]);
GO


CREATE INDEX [IX_meters_room_id] ON [dbo].[meters] ([room_id]);
GO


CREATE INDEX [IX_meters_updated_at] ON [dbo].[meters] ([updated_at]);
GO


CREATE INDEX [IX_notifications_updated_at] ON [dbo].[notifications] ([updated_at]);
GO


CREATE INDEX [IX_occupancies_contract_id] ON [dbo].[occupancies] ([contract_id]);
GO


CREATE INDEX [IX_occupancies_room_id] ON [dbo].[occupancies] ([room_id]);
GO


CREATE INDEX [IX_occupancies_tenant_id] ON [dbo].[occupancies] ([tenant_id]);
GO


CREATE INDEX [IX_occupancies_updated_at] ON [dbo].[occupancies] ([updated_at]);
GO


CREATE UNIQUE INDEX [IX_payments_code] ON [dbo].[payments] ([code]);
GO


CREATE INDEX [IX_payments_property_id] ON [dbo].[payments] ([property_id]);
GO


CREATE INDEX [IX_payments_room_id] ON [dbo].[payments] ([room_id]);
GO


CREATE INDEX [IX_payments_tenant_id] ON [dbo].[payments] ([tenant_id]);
GO


CREATE INDEX [IX_payments_updated_at] ON [dbo].[payments] ([updated_at]);
GO


CREATE UNIQUE INDEX [IX_properties_code] ON [dbo].[properties] ([code]);
GO


CREATE INDEX [IX_properties_manager_user_id] ON [dbo].[properties] ([manager_user_id]);
GO


CREATE INDEX [IX_properties_updated_at] ON [dbo].[properties] ([updated_at]);
GO


CREATE UNIQUE INDEX [IX_readings_meter_id_period] ON [dbo].[readings] ([meter_id], [period]);
GO


CREATE INDEX [IX_readings_room_id] ON [dbo].[readings] ([room_id]);
GO


CREATE INDEX [IX_readings_updated_at] ON [dbo].[readings] ([updated_at]);
GO


CREATE INDEX [IX_reservations_room_id] ON [dbo].[reservations] ([room_id]);
GO


CREATE INDEX [IX_reservations_tenant_id] ON [dbo].[reservations] ([tenant_id]);
GO


CREATE INDEX [IX_reservations_updated_at] ON [dbo].[reservations] ([updated_at]);
GO


CREATE INDEX [IX_rooms_floor_id] ON [dbo].[rooms] ([floor_id]);
GO


CREATE UNIQUE INDEX [IX_rooms_property_id_code] ON [dbo].[rooms] ([property_id], [code]);
GO


CREATE INDEX [IX_rooms_updated_at] ON [dbo].[rooms] ([updated_at]);
GO


CREATE INDEX [IX_tariffs_property_id] ON [dbo].[tariffs] ([property_id]);
GO


CREATE INDEX [IX_tariffs_updated_at] ON [dbo].[tariffs] ([updated_at]);
GO


CREATE UNIQUE INDEX [IX_tenants_code] ON [dbo].[tenants] ([code]);
GO


CREATE INDEX [IX_tenants_updated_at] ON [dbo].[tenants] ([updated_at]);
GO


CREATE INDEX [IX_tickets_assignee_user_id] ON [dbo].[tickets] ([assignee_user_id]);
GO


CREATE INDEX [IX_tickets_property_id] ON [dbo].[tickets] ([property_id]);
GO


CREATE INDEX [IX_tickets_reporter_tenant_id] ON [dbo].[tickets] ([reporter_tenant_id]);
GO


CREATE INDEX [IX_tickets_room_id] ON [dbo].[tickets] ([room_id]);
GO


CREATE INDEX [IX_tickets_updated_at] ON [dbo].[tickets] ([updated_at]);
GO


CREATE UNIQUE INDEX [IX_users_email] ON [dbo].[users] ([email]);
GO


CREATE INDEX [IX_users_updated_at] ON [dbo].[users] ([updated_at]);
GO


CREATE INDEX [IX_workspace_updated_at] ON [dbo].[workspace] ([updated_at]);
GO



CREATE INDEX [IX_room_photos_room_id] ON [dbo].[room_photos] ([room_id]);
GO
CREATE INDEX [IX_room_photos_updated_at] ON [dbo].[room_photos] ([updated_at]);
GO
CREATE OR ALTER TRIGGER dbo.tr_room_photos_updated ON dbo.[room_photos] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[room_photos] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_workspace_updated ON dbo.[workspace] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[workspace] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_users_updated ON dbo.[users] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[users] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_properties_updated ON dbo.[properties] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[properties] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_floors_updated ON dbo.[floors] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[floors] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_tariffs_updated ON dbo.[tariffs] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[tariffs] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_rooms_updated ON dbo.[rooms] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[rooms] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_reservations_updated ON dbo.[reservations] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[reservations] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_tenants_updated ON dbo.[tenants] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[tenants] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_contracts_updated ON dbo.[contracts] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[contracts] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_occupancies_updated ON dbo.[occupancies] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[occupancies] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_meters_updated ON dbo.[meters] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[meters] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_readings_updated ON dbo.[readings] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[readings] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_billing_periods_updated ON dbo.[billing_periods] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[billing_periods] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_invoices_updated ON dbo.[invoices] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[invoices] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_payments_updated ON dbo.[payments] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[payments] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_deposits_updated ON dbo.[deposits] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[deposits] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_cash_categories_updated ON dbo.[cash_categories] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[cash_categories] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_cash_entries_updated ON dbo.[cash_entries] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[cash_entries] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_tickets_updated ON dbo.[tickets] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[tickets] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_assets_updated ON dbo.[assets] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[assets] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_notifications_updated ON dbo.[notifications] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[notifications] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_audit_entries_updated ON dbo.[audit_entries] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[audit_entries] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER TRIGGER dbo.tr_ai_conversations_updated ON dbo.[ai_conversations] AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(updated_at) OR TRIGGER_NESTLEVEL() > 1 RETURN;
    UPDATE t SET updated_at = SYSDATETIME()
    FROM dbo.[ai_conversations] t JOIN inserted i ON i.id = t.id;
END
GO
CREATE OR ALTER VIEW dbo.v_room_list AS
SELECT r.id, p.name AS property_name, f.name AS floor_name, r.code, r.name, r.status, r.monthly_rent, r.deposit,
       t.full_name AS tenant_name, o.check_in_date, r.created_at, r.updated_at
FROM dbo.rooms r JOIN dbo.properties p ON p.id = r.property_id
LEFT JOIN dbo.floors f ON f.id = r.floor_id
LEFT JOIN dbo.occupancies o ON o.room_id = r.id AND o.status = 'Active'
LEFT JOIN dbo.tenants t ON t.id = o.tenant_id;

GO

CREATE OR ALTER VIEW dbo.v_invoice_items AS
SELECT i.id AS invoice_id, i.code, j.*, i.created_at, i.updated_at
FROM dbo.invoices i CROSS APPLY OPENJSON(i.items) WITH (
    kind nvarchar(60) '$.Kind', description nvarchar(500) '$.Description', quantity decimal(20,4) '$.Quantity',
    unit nvarchar(50) '$.Unit', unit_price decimal(20,4) '$.UnitPrice', amount decimal(20,4) '$.Amount',
    detail nvarchar(max) '$.Detail', price_source nvarchar(500) '$.PriceSource') j;

GO

CREATE OR ALTER VIEW dbo.v_payment_allocations AS
SELECT p.id AS payment_id, p.code, p.status, p.received_at, j.invoice_id, j.amount, p.created_at, p.updated_at
FROM dbo.payments p CROSS APPLY OPENJSON(p.allocations)
WITH (invoice_id int '$.InvoiceId', amount decimal(20,4) '$.Amount') j;

GO

CREATE OR ALTER VIEW dbo.v_invoice_balances AS
SELECT i.id, i.code, i.period, r.code AS room_code, t.full_name, i.status, i.due_date,
       s.total, COALESCE(a.paid,0) AS paid,
       CASE WHEN i.status = 'Issued' AND s.total > COALESCE(a.paid,0) THEN s.total-COALESCE(a.paid,0) ELSE 0 END AS outstanding,
       i.created_at, i.updated_at
FROM dbo.invoices i JOIN dbo.rooms r ON r.id=i.room_id JOIN dbo.tenants t ON t.id=i.tenant_id
OUTER APPLY (SELECT SUM(amount) AS subtotal FROM dbo.v_invoice_items WHERE invoice_id=i.id) b
OUTER APPLY (SELECT SUM(amount) AS adjustments FROM OPENJSON(i.adjustments) WITH(amount decimal(20,4) '$.Amount')) c
CROSS APPLY (SELECT COALESCE(b.subtotal,0)+COALESCE(c.adjustments,0) AS net) n
CROSS APPLY (SELECT CASE WHEN n.net<0 THEN 0 ELSE n.net END AS total) s
OUTER APPLY (SELECT SUM(amount) AS paid FROM dbo.v_payment_allocations WHERE invoice_id=i.id AND status='Completed') a;

GO

CREATE OR ALTER VIEW dbo.v_contract_versions AS
SELECT c.id AS contract_id, c.code, c.room_id, c.tenant_id, j.*, c.created_at, c.updated_at
FROM dbo.contracts c CROSS APPLY OPENJSON(c.versions) WITH (
    version_no int '$.VersionNo', kind nvarchar(60) '$.Kind', effective_from date '$.EffectiveFrom',
    start_date date '$.StartDate', end_date date '$.EndDate', monthly_rent decimal(20,4) '$.MonthlyRent',
    deposit decimal(20,4) '$.Deposit', payment_day int '$.PaymentDay') j;

GO

CREATE OR ALTER VIEW dbo.v_latest_changes AS
SELECT id, actor, action, entity_kind, entity_id, entity_label, description, [before], [after], reason, created_at, updated_at
FROM dbo.audit_entries;

GO

CREATE OR ALTER VIEW dbo.v_website_rooms AS
SELECT r.id AS room_id, r.code, r.name, p.id AS property_id, p.name AS property_name,
       CONCAT_WS(', ', NULLIF(p.address_line,''), NULLIF(p.ward,''), NULLIF(p.province,'')) AS address, p.hotline_phone,
       f.name AS floor_name, r.type, r.area, r.capacity, r.monthly_rent, r.deposit, r.status,
       CAST(CASE WHEN r.status = 'Available' AND h.held = 0 THEN 1 ELSE 0 END AS bit) AS is_available,
       r.description, r.amenities, r.custom_amenities, c.id AS cover_photo_id, n.photo_count, r.updated_at
FROM dbo.rooms r JOIN dbo.properties p ON p.id = r.property_id
LEFT JOIN dbo.floors f ON f.id = r.floor_id
LEFT JOIN dbo.room_photos c ON c.room_id = r.id AND c.is_cover = 1
CROSS APPLY (SELECT COUNT(*) AS photo_count FROM dbo.room_photos WHERE room_id = r.id) n
CROSS APPLY (SELECT COUNT(*) AS held FROM dbo.reservations WHERE room_id = r.id AND status = 'Active') h
WHERE r.status <> 'Hidden' AND p.status = 'Active';

GO

CREATE OR ALTER VIEW dbo.v_website_room_photos AS
SELECT i.id AS photo_id, i.room_id, i.sort_order, i.is_cover, i.content_type, i.width, i.height,
       i.thumbnail, i.content, i.updated_at
FROM dbo.room_photos i JOIN dbo.v_website_rooms r ON r.room_id = i.room_id;

GO

