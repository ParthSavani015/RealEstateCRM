-- ============================================
-- Real Estate CRM - MySQL Database Setup
-- Run this script on your MySQL Server
-- ============================================

CREATE DATABASE IF NOT EXISTS RealEstateDB;
USE RealEstateDB;

-- ── State Master ──
CREATE TABLE IF NOT EXISTS state_master (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    StateName VARCHAR(100) NOT NULL,
    IsActive TINYINT(1) DEFAULT 1
);

-- Seed states
INSERT IGNORE INTO state_master (Id, StateName) VALUES 
(1, 'Maharashtra'), (2, 'Gujarat'), (3, 'Rajasthan'), (4, 'Delhi'), (5, 'Karnataka'),
(6, 'Tamil Nadu'), (7, 'Uttar Pradesh'), (8, 'Madhya Pradesh'), (9, 'Punjab'), (10, 'Haryana');

-- ── City Master ──
CREATE TABLE IF NOT EXISTS city_master (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    CityName VARCHAR(100) NOT NULL,
    StateId INT,
    IsActive TINYINT(1) DEFAULT 1,
    FOREIGN KEY (StateId) REFERENCES state_master(Id)
);

-- Seed cities
INSERT IGNORE INTO city_master (Id, CityName, StateId) VALUES 
(1, 'Mumbai', 1), (2, 'Pune', 1), (3, 'Nagpur', 1), (4, 'Nashik', 1),
(5, 'Ahmedabad', 2), (6, 'Surat', 2), (7, 'Vadodara', 2), (8, 'Rajkot', 2),
(9, 'Jaipur', 3), (10, 'Udaipur', 3), (11, 'Jodhpur', 3),
(12, 'New Delhi', 4), (13, 'Noida', 4),
(14, 'Bengaluru', 5), (15, 'Mysuru', 5),
(16, 'Chennai', 6), (17, 'Coimbatore', 6),
(18, 'Lucknow', 7), (19, 'Varanasi', 7),
(20, 'Bhopal', 8), (21, 'Indore', 8),
(22, 'Chandigarh', 9), (23, 'Ludhiana', 9),
(24, 'Gurugram', 10), (25, 'Faridabad', 10);

-- ── Role Master ──
CREATE TABLE IF NOT EXISTS role_master (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    RoleName VARCHAR(100) NOT NULL,
    IsActive TINYINT(1) DEFAULT 1
);

-- Seed roles
INSERT IGNORE INTO role_master (Id, RoleName) VALUES 
(1, 'Administrator'), (2, 'Sales Manager'), (3, 'Sales Agent'), 
(4, 'Inventory Manager'), (5, 'Accountant'), (6, 'Project Manager'), (7, 'Viewer');

-- ── User Table ──
CREATE TABLE IF NOT EXISTS user (
    Id        INT AUTO_INCREMENT PRIMARY KEY,
    CompanyId INT          NULL,
    ProjectId INT          NULL,
    Name      VARCHAR(200) NOT NULL,
    Username  VARCHAR(100) NOT NULL UNIQUE,
    Password  VARCHAR(255) NULL,
    EmailId   VARCHAR(200) NULL,
    Mobile    VARCHAR(15)  NULL,
    UserImage VARCHAR(500) NULL,
    DOC       DATETIME     DEFAULT CURRENT_TIMESTAMP,
    DOM       DATETIME     NULL,
    IsActive  TINYINT(1)   DEFAULT 1,
    Address   VARCHAR(500) NULL,
    StateId   INT          NULL,
    CityId    INT          NULL,
    FOREIGN KEY (StateId) REFERENCES state_master(Id),
    FOREIGN KEY (CityId)  REFERENCES city_master(Id)
    -- Note: FK to company_master & project_master added after those tables are created
);

-- ── ALTER for existing databases (safe to run multiple times) ──
ALTER TABLE user ADD COLUMN IF NOT EXISTS CompanyId INT NULL AFTER Id;
ALTER TABLE user ADD COLUMN IF NOT EXISTS ProjectId INT NULL AFTER CompanyId;
ALTER TABLE user ADD COLUMN IF NOT EXISTS EmailId   VARCHAR(200) NULL AFTER Password;


-- ── User Role Mapping ──
CREATE TABLE IF NOT EXISTS user_role_mapping (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    UserId INT NOT NULL,
    RoleId INT NOT NULL,
    FOREIGN KEY (UserId) REFERENCES user(Id),
    FOREIGN KEY (RoleId) REFERENCES role_master(Id)
);

-- ── Seed default Admin user ──
INSERT IGNORE INTO user (Id, Name, Username, Mobile, IsActive, Address, StateId, CityId)
VALUES (1, 'Mohit Kumar', 'admin', '9876543210', 1, 'Main Office', 1, 1);

INSERT IGNORE INTO user_role_mapping (Id, UserId, RoleId) VALUES (1, 1, 1);

-- ── Company Master ──
CREATE TABLE IF NOT EXISTS company_master (
    Id          INT AUTO_INCREMENT PRIMARY KEY,
    CompanyName VARCHAR(200) NOT NULL,
    OwnerName   VARCHAR(200) NOT NULL,
    Email       VARCHAR(200) NULL,
    Mobile      VARCHAR(20)  NULL,
    Address     VARCHAR(500) NULL,
    StateId     INT          NULL,
    CityId      INT          NULL,
    GSTNumber   VARCHAR(20)  NULL,
    Logo        VARCHAR(500) NULL,
    IsActive    TINYINT(1)   DEFAULT 1,
    DOC         DATETIME     DEFAULT CURRENT_TIMESTAMP,
    DOM         DATETIME     NULL,
    FOREIGN KEY (StateId) REFERENCES state_master(Id),
    FOREIGN KEY (CityId)  REFERENCES city_master(Id)
);

-- Seed default company
INSERT IGNORE INTO company_master (Id, CompanyName, OwnerName, Email, Mobile, IsActive, DOC)
VALUES (1, 'RealEstate Corp', 'Mohit Kumar', 'admin@realestate.com', '9876543210', 1, NOW());

-- ── Project Master ──
CREATE TABLE IF NOT EXISTS project_master (
    Id          INT AUTO_INCREMENT PRIMARY KEY,
    CompanyId   INT          NOT NULL,
    ProjectName VARCHAR(200) NOT NULL,
    ProjectCode VARCHAR(50)  NULL,
    Location    VARCHAR(300) NULL,
    TotalUnits  INT          DEFAULT 0,
    IsActive    TINYINT(1)   DEFAULT 1,
    DOC         DATETIME     DEFAULT CURRENT_TIMESTAMP,
    DOM         DATETIME     NULL,
    FOREIGN KEY (CompanyId) REFERENCES company_master(Id)
);

-- ── Lead Status Master ──
CREATE TABLE IF NOT EXISTS lead_status_master (
    Id         INT AUTO_INCREMENT PRIMARY KEY,
    StatusName VARCHAR(100) NOT NULL,
    IsActive   TINYINT(1) DEFAULT 1,
    DOC        DATETIME DEFAULT CURRENT_TIMESTAMP,
    DOM        DATETIME NULL ON UPDATE CURRENT_TIMESTAMP
);

-- Seed lead statuses
INSERT IGNORE INTO lead_status_master (Id, StatusName, IsActive, DOC, DOM) VALUES
(1, 'New Lead',         1, NOW(), NOW()),
(2, 'Contacted',        1, NOW(), NOW()),
(3, 'Site Visit Done',  1, NOW(), NOW()),
(4, 'Interested',       1, NOW(), NOW()),
(5, 'Token Received',   1, NOW(), NOW()),
(6, 'Banakhat Done',    1, NOW(), NOW()),
(7, 'Dastavej Done',    1, NOW(), NOW()),
(8, 'Possession Given', 1, NOW(), NOW()),
(9, 'Lost / Cancelled', 1, NOW(), NOW());

-- ── Lead Source Master ──
CREATE TABLE IF NOT EXISTS lead_source_master (
    Id         INT AUTO_INCREMENT PRIMARY KEY,
    SourceName VARCHAR(50),
    IsActive   TINYINT(1) DEFAULT 1
);

-- Seed lead sources
INSERT IGNORE INTO lead_source_master (Id, SourceName) VALUES
(1, 'Call'),
(2, 'Website'),
(3, 'Walk-in'),
(4, 'Reference'),
(5, 'Social Media');

-- ── Lead Master ──
CREATE TABLE IF NOT EXISTS lead_master (
    Id                   INT AUTO_INCREMENT PRIMARY KEY,
    CompanyId            INT,
    ProjectId            INT,
    Name                 VARCHAR(100),
    Mobile               VARCHAR(20),
    Email                VARCHAR(100),
    Budget               DECIMAL(12,2),
    InterestedPropertyId INT,
    Source               VARCHAR(50),
    StatusId             INT,
    AssignedTo           INT,
    IsActive             TINYINT(1) DEFAULT 1,
    DOC                  DATETIME DEFAULT CURRENT_TIMESTAMP,
    DOM                  DATETIME NULL ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (CompanyId)            REFERENCES company_master(Id),
    FOREIGN KEY (ProjectId)            REFERENCES project_master(Id),
    FOREIGN KEY (InterestedPropertyId) REFERENCES house_master(Id),
    FOREIGN KEY (StatusId)             REFERENCES lead_status_master(Id),
    FOREIGN KEY (AssignedTo)           REFERENCES user(Id)
);

-- ── Lead Follow-up ──
CREATE TABLE IF NOT EXISTS lead_followup (
    Id               INT AUTO_INCREMENT PRIMARY KEY,
    LeadId           INT,
    FollowupDate     DATETIME,
    Remark           TEXT,
    NextFollowupDate DATETIME,
    StatusId         INT,
    DOC              DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (LeadId)   REFERENCES lead_master(Id),
    FOREIGN KEY (StatusId) REFERENCES lead_status_master(Id)
);

-- ── Payment Mode Master ──
CREATE TABLE IF NOT EXISTS payment_mode_master (
    Id       INT AUTO_INCREMENT PRIMARY KEY,
    ModeName VARCHAR(100) NOT NULL,
    IsActive TINYINT(1)  DEFAULT 1,
    DOC      DATETIME    DEFAULT CURRENT_TIMESTAMP,
    DOM      DATETIME    NULL ON UPDATE CURRENT_TIMESTAMP
);

-- Seed payment modes
INSERT IGNORE INTO payment_mode_master (Id, ModeName, IsActive) VALUES
(1, 'Cash',         1),
(2, 'Cheque',       1),
(3, 'NEFT / RTGS',  1),
(4, 'UPI',          1),
(5, 'Online Transfer', 1),
(6, 'Demand Draft', 1);

-- ── Customer Booking Order ──
CREATE TABLE IF NOT EXISTS customer_booking_order (
    Id               INT AUTO_INCREMENT PRIMARY KEY,
    LeadId           INT            NOT NULL,
    CompanyId        INT            NOT NULL,
    ProjectId        INT            NOT NULL,
    HouseId          INT            NOT NULL,
    BookingDate      DATE           NULL,
    TokenAmount      DECIMAL(14,2)  DEFAULT 0,
    DiscountAmount   DECIMAL(14,2)  DEFAULT 0,
    FinalPrice       DECIMAL(14,2)  DEFAULT 0,
    IsDelete         TINYINT(1)     DEFAULT 0,
    DOC              DATETIME       DEFAULT CURRENT_TIMESTAMP,
    DOM              DATETIME       NULL ON UPDATE CURRENT_TIMESTAMP,
    BanakhatDate     DATE           NULL,
    DastavejDate     DATE           NULL,
    PossessionDate   DATE           NULL,
    IsBanakhatDone   TINYINT(1)     DEFAULT 0,
    IsDastavejDone   TINYINT(1)     DEFAULT 0,
    IsPossessionDone TINYINT(1)     DEFAULT 0,
    FOREIGN KEY (LeadId)    REFERENCES lead_master(Id),
    FOREIGN KEY (CompanyId) REFERENCES company_master(Id),
    FOREIGN KEY (ProjectId) REFERENCES project_master(Id),
    FOREIGN KEY (HouseId)   REFERENCES house_master(Id)
);

-- ── Payment Master ──
CREATE TABLE IF NOT EXISTS payment_master (
    Id            INT AUTO_INCREMENT PRIMARY KEY,
    BookingId     INT           NOT NULL,
    PaymentModeId INT           NOT NULL,
    Remark        TEXT          NULL,
    BankName      VARCHAR(200)  NULL,
    ChequeNumber  VARCHAR(100)  NULL,
    UpiId         VARCHAR(200)  NULL,
    IsDelete      TINYINT(1)    DEFAULT 0,
    DOC           DATETIME      DEFAULT CURRENT_TIMESTAMP,
    DOM           DATETIME      NULL ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (BookingId)     REFERENCES customer_booking_order(Id),
    FOREIGN KEY (PaymentModeId) REFERENCES payment_mode_master(Id)
);

SELECT 'Database setup completed successfully!' AS Status;
