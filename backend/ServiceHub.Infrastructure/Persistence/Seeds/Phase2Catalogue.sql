SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

DECLARE @Categories TABLE
(
    Name nvarchar(100) COLLATE Latin1_General_100_CI_AS PRIMARY KEY,
    PreviousImage nvarchar(500) NOT NULL,
    LocalImage nvarchar(500) NOT NULL
);
INSERT INTO @Categories (Name, PreviousImage, LocalImage) VALUES
(N'Plumbing', N'https://bhaskarplumberserviceskphbkukatpally.in/wp-content/uploads/2026/12/WhatsApp-Image-2026-12-09-at-12.46.27-PM.jpeg', N'/images/categories/plumbing.svg'),
(N'Electrical', N'/images/categories/electrical.jpg', N'/images/categories/electrical.jpg'),
(N'Cleaning', N'https://images.unsplash.com/photo-1581578731548-c64695cc6952', N'/images/categories/cleaning.svg'),
(N'Painting', N'https://images.unsplash.com/photo-1562259949-e8e7689d7828', N'/images/categories/painting.svg'),
(N'Carpentry', N'https://images.unsplash.com/photo-1620626011761-996317b8d101', N'/images/categories/carpentry.svg'),
(N'Appliance Repair', N'https://images.pexels.com/photos/257736/pexels-photo-257736.jpeg', N'/images/categories/appliance-repair.svg');

DECLARE @Services TABLE
(
    CategoryName nvarchar(100) COLLATE Latin1_General_100_CI_AS NOT NULL,
    Name nvarchar(100) COLLATE Latin1_General_100_CI_AS NOT NULL,
    Description nvarchar(1000) NOT NULL,
    DisplayOrder int NOT NULL,
    PRIMARY KEY (CategoryName, Name)
);
INSERT INTO @Services (CategoryName, Name, Description, DisplayOrder) VALUES
(N'Plumbing', N'Tap Repair', N'Repair leaking, damaged or faulty taps and fittings.', 1),
(N'Plumbing', N'Pipe Leakage Repair', N'Locate and repair leaks in water pipes and connections.', 2),
(N'Plumbing', N'Bathroom Plumbing', N'Install, maintain or repair bathroom plumbing and fittings.', 3),
(N'Plumbing', N'Water Tank Installation', N'Install or replace household water tanks and connections.', 4),
(N'Plumbing', N'Drain Cleaning', N'Clear blocked household drains and drainage pipes.', 5),
(N'Plumbing', N'Toilet Repair', N'Repair toilet flushing mechanisms, leaks and fittings.', 6),
(N'Plumbing', N'Shower Installation', N'Install or replace shower fixtures and connections.', 7),
(N'Plumbing', N'Water Heater Plumbing', N'Connect or repair water heater plumbing and fittings.', 8),
(N'Electrical', N'Fan Installation', N'Install or replace ceiling and wall-mounted fans.', 1),
(N'Electrical', N'Wiring Repair', N'Diagnose and repair damaged household electrical wiring.', 2),
(N'Electrical', N'Switchboard Repair', N'Repair or replace faulty switches and switchboards.', 3),
(N'Electrical', N'Light Installation', N'Install or replace indoor and outdoor light fixtures.', 4),
(N'Electrical', N'Socket and Outlet Repair', N'Repair or replace damaged electrical sockets and outlets.', 5),
(N'Electrical', N'Circuit Breaker Repair', N'Repair or replace faulty household circuit breakers.', 6),
(N'Electrical', N'Ceiling Fan Repair', N'Diagnose and repair faults in ceiling fans.', 7),
(N'Electrical', N'Doorbell Installation', N'Install or replace a household doorbell.', 8),
(N'Cleaning', N'Home Deep Cleaning', N'Thoroughly clean living areas and common household surfaces.', 1),
(N'Cleaning', N'Kitchen Deep Cleaning', N'Clean kitchen surfaces, cabinets and accessible appliances.', 2),
(N'Cleaning', N'Bathroom Deep Cleaning', N'Clean bathroom fixtures, tiles and accessible surfaces.', 3),
(N'Cleaning', N'Sofa Cleaning', N'Clean upholstered sofas and seating.', 4),
(N'Cleaning', N'Carpet Cleaning', N'Clean household carpets and rugs.', 5),
(N'Cleaning', N'Floor Cleaning', N'Clean household floors and accessible floor surfaces.', 6),
(N'Cleaning', N'Window Cleaning', N'Clean accessible household windows and frames.', 7),
(N'Cleaning', N'Move-in/Move-out Cleaning', N'Clean a home before moving in or after moving out.', 8),
(N'Painting', N'Interior Wall Painting', N'Paint interior walls in homes and rooms.', 1),
(N'Painting', N'Exterior Wall Painting', N'Paint accessible exterior walls and surfaces.', 2),
(N'Painting', N'Ceiling Painting', N'Prepare and paint interior ceilings.', 3),
(N'Painting', N'Wall Preparation and Putty', N'Prepare walls and apply putty before painting.', 4),
(N'Painting', N'Door Painting', N'Prepare and paint household doors.', 5),
(N'Painting', N'Window Frame Painting', N'Prepare and paint household window frames.', 6),
(N'Painting', N'Waterproof Coating', N'Apply protective waterproof coating to suitable surfaces.', 7),
(N'Painting', N'Touch-up Painting', N'Touch up small areas of existing paintwork.', 8),
(N'Carpentry', N'Furniture Repair', N'Repair damaged household furniture and fittings.', 1),
(N'Carpentry', N'Door Repair', N'Repair wooden doors, hinges and door fittings.', 2),
(N'Carpentry', N'Cabinet Installation', N'Install household cabinets and related fittings.', 3),
(N'Carpentry', N'Shelf Installation', N'Install or replace household shelves.', 4),
(N'Carpentry', N'Wardrobe Repair', N'Repair wardrobe doors, hinges and fittings.', 5),
(N'Carpentry', N'Drawer Repair', N'Repair drawers, runners and handles.', 6),
(N'Carpentry', N'Wooden Window Repair', N'Repair wooden window frames and fittings.', 7),
(N'Carpentry', N'Furniture Assembly', N'Assemble household furniture and fittings.', 8),
(N'Appliance Repair', N'Washing Machine Repair', N'Diagnose and repair washing machine faults.', 1),
(N'Appliance Repair', N'Refrigerator Repair', N'Diagnose and repair household refrigerator faults.', 2),
(N'Appliance Repair', N'Air Conditioner Repair', N'Diagnose and repair air conditioner faults.', 3),
(N'Appliance Repair', N'Microwave Oven Repair', N'Diagnose and repair microwave oven faults.', 4),
(N'Appliance Repair', N'Dishwasher Repair', N'Diagnose and repair dishwasher faults.', 5),
(N'Appliance Repair', N'Water Purifier Repair', N'Diagnose and repair water purifier faults.', 6),
(N'Appliance Repair', N'Electric Chimney Repair', N'Diagnose and repair kitchen chimney faults.', 7),
(N'Appliance Repair', N'Clothes Dryer Repair', N'Diagnose and repair household clothes dryer faults.', 8);

DECLARE @ImageUpdates TABLE (Name nvarchar(100), PreviousImage nvarchar(500), LocalImage nvarchar(500));
DECLARE @InsertedServices TABLE (CategoryId uniqueidentifier, Name nvarchar(100) COLLATE Latin1_General_100_CI_AS);
DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

BEGIN TRANSACTION;

IF EXISTS
(
    SELECT 1 FROM @Categories expected
    LEFT JOIN dbo.ServiceCategories actual WITH (UPDLOCK, HOLDLOCK) ON actual.Name = expected.Name
    WHERE actual.Id IS NULL OR actual.IsActive = 0
)
    THROW 50001, 'An expected category is missing or inactive; no catalogue changes were applied.', 1;

IF EXISTS
(
    SELECT 1 FROM @Categories expected
    JOIN dbo.ServiceCategories actual WITH (UPDLOCK, HOLDLOCK) ON actual.Name = expected.Name
    WHERE actual.ImageUrl IS NULL OR (actual.ImageUrl <> expected.PreviousImage AND actual.ImageUrl <> expected.LocalImage)
)
    THROW 50002, 'A category image changed since approval; no catalogue changes were applied.', 1;

UPDATE actual
SET ImageUrl = expected.LocalImage, UpdatedAt = @Now
OUTPUT inserted.Name, deleted.ImageUrl, inserted.ImageUrl
    INTO @ImageUpdates (Name, PreviousImage, LocalImage)
FROM dbo.ServiceCategories actual
JOIN @Categories expected ON expected.Name = actual.Name
WHERE actual.ImageUrl <> expected.LocalImage;

INSERT INTO dbo.Services (Id, CategoryId, Name, Description, ImageUrl, IsActive, DisplayOrder, CreatedAt, UpdatedAt)
OUTPUT inserted.CategoryId, inserted.Name INTO @InsertedServices (CategoryId, Name)
SELECT NEWID(), category.Id, seed.Name, seed.Description, NULL, 1, seed.DisplayOrder, @Now, @Now
FROM @Services seed
JOIN dbo.ServiceCategories category ON category.Name = seed.CategoryName
WHERE NOT EXISTS
(
    SELECT 1 FROM dbo.Services existing WITH (UPDLOCK, HOLDLOCK)
    WHERE existing.CategoryId = category.Id AND existing.Name = seed.Name
);

COMMIT TRANSACTION;

SELECT 'Image updated' AS Result, Name, PreviousImage, LocalImage FROM @ImageUpdates ORDER BY Name;
SELECT CASE WHEN added.Name IS NULL THEN 'Already existed' ELSE 'Inserted' END AS Result,
       seed.CategoryName, seed.Name
FROM @Services seed
JOIN dbo.ServiceCategories category ON category.Name = seed.CategoryName
LEFT JOIN @InsertedServices added ON added.CategoryId = category.Id AND added.Name = seed.Name
ORDER BY seed.CategoryName, seed.DisplayOrder;
