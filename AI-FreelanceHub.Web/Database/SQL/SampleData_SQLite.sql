/*
    AI-FreelanceHub SQLite sample data
    Converted from the supplied SQL Server Sample Data script.
    Run after CreateTables_SQLite.sql, only when initializing a new database.
*/
PRAGMA foreign_keys = ON;

/* =====================================================================
   AI Projects and Services Freelancing Platform
   Database : AIFreelanceDB
   Script   : Sample data (INSERT statements) for all 17 tables

   IMPORTANT
   - Run this on a FRESH database right after the CREATE TABLE script.
     The foreign keys below rely on IDENTITY values starting at 1.
   - Run this BEFORE creating triggers (so the triggers do not fire
     on the sample data).
   - PasswordHash values are placeholders. Real hashes are created by the
     ASP.NET app at registration.
   ===================================================================== */

/* ---------------------------------------------------------------------
   1. UserAccount  (44 rows)
      UserID  1-10  : Admin
      UserID 11-20  : Manager
      UserID 21-32  : Client
      UserID 33-44  : Freelancer
   --------------------------------------------------------------------- */
INSERT INTO UserAccount (Email, PasswordHash, UserRole, IsActive, CreatedDate) VALUES
-- Admins (1-10)
('nimal.perera@aifreelance.com',         'AQAAAAIAAYagAAAAECgUhCsjbR/bjb3oeaiVxwnUTGTfjhRcORrcqkrnbpxwQyDEiPgBwuzTYVNgnRCx7g==', 'Admin', 1, '2025-06-01'),
('kasun.silva@aifreelance.com',          'AQAAAAIAAYagAAAAEJCCY6/rv44y7Q+kzVl/mtb0TQXFvzRTZyxZTXyigVV1kt3uj52PMVTbgp+vYXs1JQ==', 'Admin', 1, '2025-06-01'),
('dilani.fernando@aifreelance.com',      'AQAAAAIAAYagAAAAECfwu+uYXIadlzV8mHwmlX3RqPTLTPw2Gzn7Wa94oPZJHDzED6JT5XZFQu8OUhqhzA==', 'Admin', 1, '2025-06-15'),
('ruwan.jayasinghe@aifreelance.com',     'AQAAAAIAAYagAAAAEK8inMlGgIeiHRe3wtoj6c/vXg9WwXcD5t7PR5II+p0l9Zu5RZh5UxPbw2LxbJsoLA==', 'Admin', 1, '2025-07-01'),
('sanduni.wickramasinghe@aifreelance.com','AQAAAAIAAYagAAAAEIxgaHiYHRBZionCCCPhqNvFfAiK7vAQo2dpJn23wZYSKhbRSw7Uzc/Vgh70tRfk6w==','Admin', 1, '2025-07-10'),
('chamara.bandara@aifreelance.com',      'AQAAAAIAAYagAAAAEOkh/bOxwDDG0DZtE/wLouWBoXZBpvAJVVrYfmpYDlZBHwAIr1Vb2xyY8AiLCeXO4A==', 'Admin', 1, '2025-08-01'),
('tharushi.desilva@aifreelance.com',     'AQAAAAIAAYagAAAAEMrqQOodtGXFE81NfRh0KOaB7dRbuHD+3+41pfMjUY3ulj7N1AID3YqNXjdKrC2lRg==', 'Admin', 1, '2025-08-15'),
('isuru.gunawardena@aifreelance.com',    'AQAAAAIAAYagAAAAEEmSnRirkcOO0s18dIJUcxcUkuvPuwy/bTxOs0+3gMhQENpoITtjPdkqOKqaOwkvWg==', 'Admin', 1, '2025-09-01'),
('nadeesha.rathnayake@aifreelance.com',  'AQAAAAIAAYagAAAAEBoipW7bLfazlneCibKt07BS0NUbRacgFpDBmYDO0hfqIan971/Pz5LPt8bIbsKi8w==', 'Admin', 1, '2025-09-10'),
('pradeep.kumara@aifreelance.com',       'AQAAAAIAAYagAAAAEO+vxmJEtOI3u+2y0qbB23rbURX7ulNwOP2eT66V/1SiZHi93KZCoI8uSnkr+/hlsg==', 'Admin', 0, '2025-09-20'),
-- Managers (11-20)
('amaya.senanayake@aifreelance.com',     'AQAAAAIAAYagAAAAEDIiSC0rmDZgBbGbEPMCVw1E+KGoqQCZ3orGtIXng1Lj9iwD3o6/65OqnYFDsv1KsA==', 'Manager', 1, '2025-06-05'),
('lahiru.dissanayake@aifreelance.com',   'AQAAAAIAAYagAAAAEJ4gUMC8QaF6/5yMjXNjJh5ErL/FUI3MlgDsaKzZ58cQrX90KDDUSzDOg9mGtQDk7g==', 'Manager', 1, '2025-06-20'),
('hasini.abeywickrama@aifreelance.com',  'AQAAAAIAAYagAAAAELU3NZJo5961eUFOtD1lWuZLf4ThCx4ilVgHjHEsGUwKtVGWdsKMOIMcqM1x+FyIBA==', 'Manager', 1, '2025-07-05'),
('tharindu.weerasinghe@aifreelance.com', 'AQAAAAIAAYagAAAAEKKroAozwLboKdvWVphn4uCVBjTpLP04QIV/6fyoV+Tt8GpuwM2qOEsDtzKy/0dRXQ==', 'Manager', 1, '2025-07-15'),
('kavindi.herath@aifreelance.com',       'AQAAAAIAAYagAAAAEA9Vx0ieGToQveJWfbzwbTOz2nrF5vH9TwEBqLbQaAc82hEiI/+7vc6f+w+aRIdPmw==', 'Manager', 1, '2025-08-05'),
('sajith.ranasinghe@aifreelance.com',    'AQAAAAIAAYagAAAAEMcatH+O0F7wQ3NXCRF1BF1OS6H+VlR0o3ekA/byYFLrznV/0MPLQ8H3g5iaCcsvIQ==', 'Manager', 1, '2025-08-20'),
('malsha.karunaratne@aifreelance.com',   'AQAAAAIAAYagAAAAEP30jTCk8hX/F7iAlKARKUdAUFTvvc5LDWw3xbOwtVOUkkl0C235vBNmmH1ppByxeg==', 'Manager', 1, '2025-09-05'),
('dinesh.samarasinghe@aifreelance.com',  'AQAAAAIAAYagAAAAEFI9aeoF6+579YqxbxrhzSMekD/HO9PbC3zBFLXYqGe0IYG8njdig+6rhNjUqAUblQ==', 'Manager', 1, '2025-09-15'),
('ishara.peiris@aifreelance.com',        'AQAAAAIAAYagAAAAEMXIOV51YugZ5QNw6q9l6gD3507RyDZJdXA2GgScoMsf3ub4fxqhkzaXS3PO0v3X8A==', 'Manager', 1, '2025-10-01'),
('gayan.liyanage@aifreelance.com',       'AQAAAAIAAYagAAAAEIp+0mu50iX8hip+12yfCN5hjUyosFFIiwDAZ59nHlLcxhoZSX3meVaIMaKjpiCmzA==', 'Manager', 1, '2025-10-10'),
-- Clients (21-32)
('contact@technova.com',                 'AQAAAAIAAYagAAAAECtf2xamDEvHRewdfnSHfGhR/fBUtO0hjw1lBYrMxCv8CgnwurdZqMDtXdaDTbscdA==', 'Client', 1, '2025-11-05'),
('info@medicare-analytics.com',          'AQAAAAIAAYagAAAAEOo9bFKSpqKkILow5julFKwrirOBH1rggFQgNrlZZfUX/+2/NasgIk1RyTVeExyW8Q==', 'Client', 1, '2025-11-20'),
('hello@retailhub.com',                  'AQAAAAIAAYagAAAAENjjJErwMW80J3ffbQ2saIylw385yaLDZ5SS9nhMNoQFzP1SSxMkyfVuwiu/bw3dSA==', 'Client', 1, '2025-12-02'),
('projects@finsecure.com',               'AQAAAAIAAYagAAAAELsU1j50ICesxPbnqTvkmOrWgmWmqGgbePviBVJPy1/tbezl7Y9Rx/rGZHv9qC4sZA==', 'Client', 1, '2025-12-10'),
('admin@edusmart.edu',                   'AQAAAAIAAYagAAAAEC6iBOqAUJlJUJsVsg5awVdcRdQl4uFnYfmMDDaNRfFrqC7piFpRg3h3VWoRNwVsIg==', 'Client', 1, '2026-01-15'),
('it@agrogrow.lk',                       'AQAAAAIAAYagAAAAEHsj7Fx9k/poxcm9+VGEku0Dl68pIXiybCfPbXZ/JM49Rc/9Sg5aW79VLp5Ziot3Bw==', 'Client', 1, '2026-02-20'),
('ops@logitrack.ae',                     'AQAAAAIAAYagAAAAEMQNZm2BfuTC3zn5ZN6aQ40v4MsHao8YmAe9i1gCF7qhuTS1gCluxzP08xJj250NuA==', 'Client', 1, '2026-03-18'),
('tech@greenenergy.de',                  'AQAAAAIAAYagAAAAEJ8nqYml5+lQBIK2jRU1TavNkZ2r26Om550Nsdb/hR3dR5byCaG0C01GUMOP060fbA==', 'Client', 1, '2026-05-02'),
('studio@streamline.com',                'AQAAAAIAAYagAAAAEPrWGU5nqsAwaI3a/dfJVO1s/wD2iRx0Ygl5rpF98IDAIhYTFAQ2zmDtbCXnsZsFpw==', 'Client', 1, '2026-02-25'),
('rnd@autodrive.jp',                     'AQAAAAIAAYagAAAAEKI71M0KISZRhnrsYnr3DAZTOFCFV0a1XoJYDQlXSbUpS1jgcipEqG2UCghd0jIj6g==', 'Client', 1, '2026-06-30'),
('digital@travelease.lk',                'AQAAAAIAAYagAAAAEDMO/9drvZkWQUAKMwHKUduZiptnai+/+IPmvC4Xb6xvkD8X7qI7M9jGyaHcnnzMLQ==', 'Client', 1, '2026-08-12'),
('it@brightfuture.ca',                   'AQAAAAIAAYagAAAAEMFhbVO6pj22ItUSFqeOod64d4GaCUZkqOmf8xw2qGKCS6LOOEs2x+I5QRxDtVsAiw==', 'Client', 1, '2026-11-20'),
-- Freelancers (33-44)
('ayesha.khan@mail.com',                 'AQAAAAIAAYagAAAAENhr5r6mv7spPoHpZnuLhQ9A9uhAu61vDM5XsgKc7/E5sENyEyMe/MK2PkOXkTOz7g==', 'Freelancer', 1, '2025-10-12'),
('ravindu.madushanka@mail.com',          'AQAAAAIAAYagAAAAEIg2vKzFR1I3BXlHwcsqfmwKX0/8xoQlq0Zri8d1hECcTdFE+kf4BCVAqwRBaM7N1g==', 'Freelancer', 1, '2025-10-30'),
('priya.sharma@mail.com',                'AQAAAAIAAYagAAAAEBAqH6NWR6TtM2Ha3JYUnVT4XlGKApGbj6XOcoS1e2P1p/XLHlBllwolPTDZIwjMkA==', 'Freelancer', 1, '2025-11-15'),
('michael.chen@mail.com',                'AQAAAAIAAYagAAAAEInGSNxr3JkGmcqvdUJb//koQebxEYr8CWr/z1qoKbK5w0+oWKBrCm6gwiTUKHuUXA==', 'Freelancer', 1, '2025-11-18'),
('sofia.martinez@mail.com',              'AQAAAAIAAYagAAAAEOm9V4ciz+2/MhXxLWJjYXfOt7bBdG4r1wm2E+puE0yicrXtN/KBhjNFZAdxFaXVHg==', 'Freelancer', 0, '2025-12-05'),
('tharaka.weerakoon@mail.com',           'AQAAAAIAAYagAAAAEEfguYD4IAWCcngEaL/T7fHbRXpq7Fi9SMLLQSAX/rTYpN4kxFNIctXUBENVmdgguQ==', 'Freelancer', 1, '2025-12-20'),
('james.wilson@mail.com',                'AQAAAAIAAYagAAAAEH5rsDN39ildKq+6Gfn3izFCcqu5m37iZrrc17hL2dc2yedQYtIHdPhC+UeSP4A0cA==', 'Freelancer', 1, '2025-12-28'),
('fatima.zahra@mail.com',                'AQAAAAIAAYagAAAAEFyWcOHwuw+PfeLPFkj7SEaXJBi7LpkwAUzc5V0e6TNlHewb5vehHvYKA679bZPQvw==', 'Freelancer', 1, '2026-01-08'),
('arjun.mehta@mail.com',                 'AQAAAAIAAYagAAAAEMj3ICneCfbKepJ9yfLT91yGKI9XWOFE9IJCIQAuNbfgbFMjo4Z6RBg4phZ0UeyZKw==', 'Freelancer', 1, '2025-12-30'),
('emily.johnson@mail.com',               'AQAAAAIAAYagAAAAEBWHITLggpIo6ietAYISoxtO07aS9zjcuA6RCk1FdfxuMdHVx0n9p1ZRurNnHrE6Og==', 'Freelancer', 1, '2026-01-18'),
('hiroshi.tanaka@mail.com',              'AQAAAAIAAYagAAAAEMwx0C+E7ESkCyexkmV8neU+Q6a0WdUWydG0wTS9cxj+UPNwinAeMLMkpv2S5E9SAA==', 'Freelancer', 1, '2026-01-05'),
('nethmi.ranasinghe@mail.com',           'AQAAAAIAAYagAAAAEBsgx54pr04IglAV0BtCJnX3DM7nJkc99tyKRMYNxB+WnUw2vBpLa9UpNcy7rhzHUg==', 'Freelancer', 1, '2026-11-22');

/* ---------------------------------------------------------------------
   2. Admin  (10 rows)
   --------------------------------------------------------------------- */
INSERT INTO Admin (UserID, FirstName, LastName, Phone, HireDate, Status) VALUES
(1,  'Nimal',    'Perera',         '+94 71 100 0001', '2025-06-01', 'Active'),
(2,  'Kasun',    'Silva',          '+94 71 100 0002', '2025-06-01', 'Active'),
(3,  'Dilani',   'Fernando',       '+94 71 100 0003', '2025-06-15', 'Active'),
(4,  'Ruwan',    'Jayasinghe',     '+94 71 100 0004', '2025-07-01', 'Active'),
(5,  'Sanduni',  'Wickramasinghe', '+94 71 100 0005', '2025-07-10', 'Active'),
(6,  'Chamara',  'Bandara',        '+94 71 100 0006', '2025-08-01', 'Active'),
(7,  'Tharushi', 'De Silva',       '+94 71 100 0007', '2025-08-15', 'Active'),
(8,  'Isuru',    'Gunawardena',    '+94 71 100 0008', '2025-09-01', 'Active'),
(9,  'Nadeesha', 'Rathnayake',     NULL,              '2025-09-10', 'Active'),
(10, 'Pradeep',  'Kumara',         '+94 71 100 0010', '2025-09-20', 'Inactive');

/* ---------------------------------------------------------------------
   3. Manager  (10 rows)
   --------------------------------------------------------------------- */
INSERT INTO Manager (UserID, FirstName, LastName, Phone, Department, HireDate, Status) VALUES
(11, 'Amaya',   'Senanayake',   '+94 77 200 0001', 'Operations',        '2025-06-05', 'Active'),
(12, 'Lahiru',  'Dissanayake',  '+94 77 200 0002', 'Finance',           '2025-06-20', 'Active'),
(13, 'Hasini',  'Abeywickrama', '+94 77 200 0003', 'Analytics',         '2025-07-05', 'Active'),
(14, 'Tharindu','Weerasinghe',  '+94 77 200 0004', 'Marketing',         '2025-07-15', 'Active'),
(15, 'Kavindi', 'Herath',       '+94 77 200 0005', 'Customer Success',  '2025-08-05', 'Active'),
(16, 'Sajith',  'Ranasinghe',   '+94 77 200 0006', 'Operations',        '2025-08-20', 'Active'),
(17, 'Malsha',  'Karunaratne',  '+94 77 200 0007', 'Finance',           '2025-09-05', 'Active'),
(18, 'Dinesh',  'Samarasinghe', '+94 77 200 0008', 'Analytics',         '2025-09-15', 'Active'),
(19, 'Ishara',  'Peiris',       NULL,              'Quality Assurance', '2025-10-01', 'Active'),
(20, 'Gayan',   'Liyanage',     '+94 77 200 0010', 'Strategy',          '2025-10-10', 'Active');

/* ---------------------------------------------------------------------
   4. Freelancer  (12 rows)  UserID 33-44
   --------------------------------------------------------------------- */
INSERT INTO Freelancer (UserID, FirstName, LastName, Phone, Country, HourlyRate, Bio, JoinDate, AccountStatus, ApprovedByAdminID) VALUES
(33, 'Ayesha',  'Khan',       '+92 300 111 0001', 'Pakistan',  45.00, 'Machine learning engineer focused on predictive modeling and tabular data.',          '2025-10-12', 'Active',    1),
(34, 'Ravindu', 'Madushanka', '+94 76 111 0002',  'Sri Lanka', 30.00, 'Computer vision developer working with OpenCV and YOLO.',                              '2025-10-30', 'Active',    2),
(35, 'Priya',   'Sharma',     '+91 98 111 0003',  'India',     35.00, 'NLP specialist building chatbots and text classification systems.',                    '2025-11-15', 'Active',    3),
(36, 'Michael', 'Chen',       '+65 81 111 0004',  'Singapore', 60.00, 'Deep learning researcher with experience in medical imaging.',                         '2025-11-18', 'Active',    4),
(37, 'Sofia',   'Martinez',   '+34 61 111 0005',  'Spain',     55.00, 'Generative AI and prompt engineering consultant.',                                     '2025-12-05', 'Suspended', 5),
(38, 'Tharaka', 'Weerakoon',  '+94 71 111 0006',  'Sri Lanka', 28.00, 'Data analyst building Power BI dashboards and clean data pipelines.',                  '2025-12-20', 'Active',    1),
(39, 'James',   'Wilson',     '+44 78 111 0007',  'UK',        70.00, 'MLOps engineer specialising in model deployment and monitoring.',                      '2025-12-28', 'Active',    2),
(40, 'Fatima',  'Zahra',      '+212 6 111 0008',  'Morocco',   40.00, 'Speech recognition and audio AI developer.',                                           '2026-01-08', 'Active',    3),
(41, 'Arjun',   'Mehta',      '+91 99 111 0009',  'India',     38.00, 'Recommender systems and data cleaning expert.',                                        '2025-12-30', 'Active',    4),
(42, 'Emily',   'Johnson',    '+1 415 111 0010',  'USA',       80.00, 'LLM fine-tuning and generative AI solutions architect.',                               '2026-01-18', 'Active',    5),
(43, 'Hiroshi', 'Tanaka',     '+81 90 111 0011',  'Japan',     65.00, 'Reinforcement learning and computer vision engineer.',                                 '2026-01-05', 'Active',    1),
(44, 'Nethmi',  'Ranasinghe', '+94 70 111 0012',  'Sri Lanka', 32.00, 'Junior data analyst, recently joined the platform.',                                   '2026-11-22', 'Pending',   NULL);

/* ---------------------------------------------------------------------
   5. Client  (12 rows)  UserID 21-32
   --------------------------------------------------------------------- */
INSERT INTO Client (UserID, OrganizationName, ContactPerson, Phone, Country, Industry, JoinDate, AccountStatus, ApprovedByAdminID) VALUES
(21, 'TechNova Solutions',    'Dilshan Perera',  '+94 11 300 0001', 'Sri Lanka', 'Information Technology', '2025-11-05', 'Active',  1),
(22, 'MediCare Analytics',    'Wei Lim',         '+65 6 300 0002',  'Singapore', 'Healthcare',            '2025-11-20', 'Active',  2),
(23, 'RetailHub Global',      'Olivia Brown',    '+44 20 300 0003', 'UK',        'Retail',                '2025-12-02', 'Active',  3),
(24, 'FinSecure Bank',        'Rahul Verma',     '+91 22 300 0004', 'India',     'Banking',               '2025-12-10', 'Active',  4),
(25, 'EduSmart Academy',      'Chloe Taylor',    '+61 2 300 0005',  'Australia', 'Education',             '2026-01-15', 'Active',  5),
(26, 'AgriGrow Systems',      'Nuwan Gamage',    '+94 81 300 0006', 'Sri Lanka', 'Agriculture',           '2026-02-20', 'Active',  1),
(27, 'LogiTrack Logistics',   'Omar Al-Farsi',   '+971 4 300 0007', 'UAE',       'Logistics',             '2026-03-18', 'Active',  2),
(28, 'GreenEnergy Corp',      'Anna Schmidt',    '+49 30 300 0008', 'Germany',   'Energy',                '2026-05-02', 'Active',  3),
(29, 'StreamLine Media',      'Jack Miller',     '+1 212 300 0009', 'USA',       'Media',                 '2026-02-25', 'Active',  4),
(30, 'AutoDrive Motors',      'Kenji Sato',      '+81 3 300 0010',  'Japan',     'Automotive',            '2026-06-30', 'Active',  5),
(31, 'TravelEase Lanka',      'Sachini Perera',  '+94 91 300 0011', 'Sri Lanka', 'Tourism',               '2026-08-12', 'Active',  1),
(32, 'BrightFuture Telecom',  'Emma Wilson',     '+1 416 300 0012', 'Canada',    'Telecommunications',    '2026-11-20', 'Pending', NULL);

/* ---------------------------------------------------------------------
   6. AISkillCategory  (10 rows)
   --------------------------------------------------------------------- */
INSERT INTO AISkillCategory (CategoryName, Description) VALUES
('Machine Learning',          'Algorithms that learn patterns from data for prediction and classification.'),
('Deep Learning',             'Neural network based models such as CNNs and transformers.'),
('Natural Language Processing','Understanding and generating human language.'),
('Computer Vision',           'Analysing images and video for detection and recognition.'),
('Generative AI',             'Models that generate text, images and other content.'),
('Data Analytics',            'Cleaning, analysing and visualising data for decisions.'),
('Reinforcement Learning',    'Agents that learn through rewards and interaction.'),
('Speech and Audio AI',       'Speech recognition, synthesis and audio processing.'),
('MLOps',                     'Deployment, monitoring and maintenance of ML models.'),
('Recommender Systems',       'Personalised suggestion engines for products and content.');

/* ---------------------------------------------------------------------
   7. AISkill  (19 rows)
   --------------------------------------------------------------------- */
INSERT INTO AISkill (CategoryID, SkillName) VALUES
(1,  'Scikit-learn'),
(1,  'XGBoost'),
(1,  'Predictive Modeling'),
(2,  'TensorFlow'),
(2,  'PyTorch'),
(2,  'Convolutional Neural Networks'),
(3,  'BERT and Transformers'),
(3,  'Text Classification'),
(3,  'spaCy'),
(4,  'OpenCV'),
(4,  'YOLO Object Detection'),
(5,  'Prompt Engineering'),
(5,  'LLM Fine-Tuning'),
(6,  'Power BI'),
(6,  'Pandas and Data Cleaning'),
(7,  'Reinforcement Learning with Gym'),
(8,  'Speech Recognition'),
(9,  'MLflow and Model Deployment'),
(10, 'Collaborative Filtering');

/* ---------------------------------------------------------------------
   8. AIService  (12 rows)
   --------------------------------------------------------------------- */
INSERT INTO AIService (CategoryID, ServiceName, Description, BasePrice) VALUES
(1,  'Custom ML Model Development',  'End-to-end development of a custom machine learning model.',        1500.00),
(6,  'Predictive Analytics Dashboard','Interactive dashboard with forecasting and KPIs.',                  1200.00),
(2,  'Deep Learning Model Training', 'Training and tuning of deep neural networks.',                      2000.00),
(3,  'Chatbot Development',          'Conversational chatbot for support or sales.',                      1800.00),
(3,  'Sentiment Analysis System',    'Classifies customer feedback as positive, neutral or negative.',     900.00),
(4,  'Image Classification Solution','Model that classifies images into defined categories.',             1600.00),
(4,  'Object Detection System',      'Detects and locates objects in images or video.',                   2200.00),
(5,  'Generative AI Content Tool',   'Tool that generates marketing or product content.',                 2500.00),
(5,  'LLM Fine-Tuning Service',      'Fine-tuning a large language model on company data.',               3000.00),
(8,  'Speech-to-Text Integration',   'Integrates speech recognition into an application.',                1400.00),
(9,  'ML Model Deployment',          'Deploys and monitors models in production.',                        1300.00),
(10, 'Recommendation Engine',        'Personalised product or content recommendations.',                  2100.00);

/* ---------------------------------------------------------------------
   9. FreelancerSkill  (33 rows)
   --------------------------------------------------------------------- */
INSERT INTO FreelancerSkill (FreelancerID, SkillID, ProficiencyLevel, YearsExperience) VALUES
(1,  1,  'Expert',       6),
(1,  2,  'Advanced',     4),
(1,  3,  'Expert',       6),
(2,  10, 'Advanced',     3),
(2,  11, 'Intermediate', 2),
(2,  5,  'Intermediate', 2),
(3,  7,  'Expert',       5),
(3,  8,  'Advanced',     4),
(3,  9,  'Advanced',     3),
(4,  4,  'Expert',       7),
(4,  5,  'Expert',       6),
(4,  6,  'Advanced',     5),
(5,  12, 'Expert',       3),
(5,  13, 'Advanced',     2),
(5,  7,  'Intermediate', 2),
(6,  14, 'Advanced',     4),
(6,  15, 'Expert',       5),
(7,  18, 'Expert',       6),
(7,  1,  'Advanced',     5),
(7,  4,  'Advanced',     4),
(8,  17, 'Advanced',     4),
(8,  5,  'Intermediate', 3),
(9,  19, 'Advanced',     4),
(9,  3,  'Intermediate', 3),
(9,  15, 'Advanced',     4),
(10, 13, 'Expert',       4),
(10, 12, 'Expert',       4),
(10, 5,  'Expert',       6),
(11, 16, 'Expert',       6),
(11, 10, 'Advanced',     5),
(11, 6,  'Expert',       6),
(12, 14, 'Intermediate', 2),
(12, 15, 'Intermediate', 2);

/* ---------------------------------------------------------------------
   10. FreelancerService  (20 rows)
   --------------------------------------------------------------------- */
INSERT INTO FreelancerService (FreelancerID, ServiceID, CustomRate) VALUES
(1,  1,  1400.00),
(1,  2,  1100.00),
(2,  6,  1500.00),
(2,  7,  2100.00),
(3,  4,  1700.00),
(3,  5,   850.00),
(4,  3,  2200.00),
(4,  6,  1800.00),
(5,  8,  2400.00),
(5,  9,  2900.00),
(6,  2,  1000.00),
(7,  11, 1250.00),
(7,  1,  1600.00),
(8,  10, 1350.00),
(9,  12, 2000.00),
(10, 9,  3200.00),
(10, 8,  2600.00),
(11, 7,  2300.00),
(11, 3,  1900.00),
(12, 2,   950.00);

/* ---------------------------------------------------------------------
   11. Project  (14 rows)
   --------------------------------------------------------------------- */
INSERT INTO Project (ClientID, Title, Description, Budget, PostedDate, Deadline, ProjectStatus) VALUES
(1,  'Customer Churn Prediction Model',          'Build a model to predict which customers are likely to cancel their subscription.',   3500.00, '2026-01-10', '2026-03-15', 'Completed'),
(2,  'Medical Image Classification for X-Rays',  'Classify chest X-ray images to support early diagnosis.',                              6000.00, '2026-01-20', '2026-04-30', 'Completed'),
(3,  'Product Recommendation Engine',            'Personalised product recommendations for the online store.',                          5500.00, '2026-02-05', '2026-05-20', 'Completed'),
(4,  'Fraud Detection System',                   'Detect fraudulent card transactions in near real time.',                              8000.00, '2026-02-15', '2026-06-30', 'Completed'),
(5,  'Student Support Chatbot',                  'Chatbot answering admissions and course questions for students.',                     3000.00, '2026-03-01', '2026-05-15', 'Completed'),
(6,  'Crop Disease Detection using Computer Vision','Detect crop diseases from leaf photos taken by farmers.',                          4500.00, '2026-04-10', '2026-08-30', 'Completed'),
(7,  'Delivery Demand Forecasting',              'Forecast daily delivery demand to plan routes and staffing.',                         4000.00, '2026-05-12', '2026-09-30', 'In Progress'),
(9,  'Marketing Content Generator',              'Generative AI tool for social media and campaign copy.',                              5000.00, '2026-06-01', '2026-12-20', 'In Progress'),
(8,  'Energy Consumption Analytics Dashboard',   'Dashboard showing energy usage trends and anomalies.',                                2800.00, '2026-07-15', '2026-12-31', 'Assigned'),
(10, 'Driver Voice Command Recognition',         'Speech recognition for in-car voice commands.',                                       4800.00, '2026-08-20', '2027-01-31', 'Assigned'),
(11, 'Tourism Review Sentiment Analysis',        'Analyse hotel and tour reviews to measure customer sentiment.',                       1800.00, '2026-10-05', DATE('now','+60 days'), 'Open'),
(10, 'Lane Detection for Autonomous Driving',    'Real-time lane detection model for test vehicles.',                                   9000.00, '2026-10-20', DATE('now','+90 days'), 'Open'),
(9,  'Stock Price Prediction Prototype',         'Prototype model predicting short-term price movement.',                               2500.00, '2026-03-10', '2026-06-10', 'Cancelled'),
(3,  'Retail Sales Forecast Dashboard',          'Dashboard forecasting weekly sales per store.',                                       2200.00, '2026-11-10', DATE('now','+75 days'), 'Open');

/* ---------------------------------------------------------------------
   12. ProjectRequirement  (32 rows)
   --------------------------------------------------------------------- */
INSERT INTO ProjectRequirement (ProjectID, SkillID, RequiredLevel, Notes) VALUES
(1,  1,  'Advanced',     'Experience with classification models'),
(1,  3,  'Advanced',     NULL),
(1,  15, 'Intermediate', 'Cleaning customer records'),
(2,  6,  'Expert',       'Medical imaging experience preferred'),
(2,  4,  'Advanced',     NULL),
(2,  10, 'Intermediate', NULL),
(3,  19, 'Advanced',     NULL),
(3,  15, 'Advanced',     'Large transaction dataset'),
(4,  2,  'Advanced',     'Imbalanced data handling'),
(4,  1,  'Advanced',     NULL),
(4,  18, 'Intermediate', 'Deployment to cloud'),
(5,  7,  'Advanced',     NULL),
(5,  8,  'Advanced',     NULL),
(6,  10, 'Advanced',     NULL),
(6,  11, 'Intermediate', NULL),
(6,  5,  'Intermediate', NULL),
(7,  3,  'Advanced',     'Time series forecasting'),
(7,  15, 'Intermediate', NULL),
(8,  12, 'Expert',       NULL),
(8,  13, 'Advanced',     'Fine-tune on brand voice'),
(9,  14, 'Advanced',     NULL),
(9,  15, 'Advanced',     NULL),
(10, 17, 'Advanced',     'Noisy in-car audio'),
(10, 5,  'Intermediate', NULL),
(11, 8,  'Intermediate', NULL),
(11, 9,  'Intermediate', NULL),
(12, 10, 'Expert',       'Real-time performance required'),
(12, 11, 'Advanced',     NULL),
(12, 6,  'Advanced',     NULL),
(13, 3,  'Advanced',     NULL),
(14, 14, 'Intermediate', NULL),
(14, 3,  'Intermediate', NULL);

/* ---------------------------------------------------------------------
   13. Proposal  (31 rows)
       Proposal IDs 1-31 follow the order below.
   --------------------------------------------------------------------- */
INSERT INTO Proposal (ProjectID, FreelancerID, BidAmount, EstimatedDays, CoverLetter, SubmittedDate, ProposalStatus) VALUES
-- Project 1
(1,  1,  3200.00,  40, 'I have built several churn models and can deliver with full documentation.',   '2026-01-12', 'Accepted'),
(1,  7,  3400.00,  45, 'Strong experience in classification and deployment.',                           '2026-01-13', 'Rejected'),
(1,  9,  3100.00,  50, 'I can start immediately and offer weekly progress reports.',                    '2026-01-14', 'Rejected'),
-- Project 2
(2,  4,  5800.00,  80, 'Worked on medical imaging classifiers using CNNs.',                             '2026-01-22', 'Accepted'),
(2, 11,  5900.00,  75, 'Computer vision engineer with CNN experience.',                                 '2026-01-23', 'Rejected'),
(2,  2,  5500.00,  90, 'I can build the classifier with OpenCV preprocessing.',                         '2026-01-25', 'Rejected'),
-- Project 3
(3,  9,  5200.00,  70, 'Collaborative filtering is my main specialty.',                                 '2026-02-07', 'Accepted'),
(3,  1,  5400.00,  75, 'I can combine content based and collaborative approaches.',                     '2026-02-08', 'Rejected'),
-- Project 4
(4,  7,  7600.00, 100, 'I will deliver a deployed fraud model with monitoring.',                        '2026-02-17', 'Accepted'),
(4,  1,  7800.00,  95, 'Experienced with imbalanced data and boosting models.',                         '2026-02-18', 'Rejected'),
(4,  4,  8200.00,  90, 'Deep learning approach with strong evaluation.',                                '2026-02-19', 'Rejected'),
-- Project 5
(5,  3,  2800.00,  45, 'I have built several NLP chatbots for education clients.',                      '2026-03-03', 'Accepted'),
(5,  5,  3100.00,  40, 'Generative AI based chatbot with fast delivery.',                               '2026-03-04', 'Rejected'),
-- Project 6
(6,  2,  4200.00, 100, 'I can train a leaf disease detector with YOLO.',                                '2026-04-12', 'Accepted'),
(6, 11,  4600.00,  90, 'Computer vision experience with agricultural imagery.',                         '2026-04-13', 'Rejected'),
-- Project 7
(7,  1,  3800.00,  90, 'Time series and demand forecasting experience.',                                '2026-05-14', 'Accepted'),
(7,  6,  3600.00, 100, 'I can build forecasts and dashboards together.',                                '2026-05-15', 'Rejected'),
-- Project 8
(8, 10,  4900.00, 120, 'I fine-tune LLMs for brand specific content generation.',                       '2026-06-03', 'Accepted'),
(8,  5,  4700.00, 130, 'Prompt engineering and content workflows.',                                     '2026-06-04', 'Rejected'),
-- Project 9
(9,  6,  2600.00,  60, 'Power BI dashboards are my specialty.',                                         '2026-07-17', 'Accepted'),
(9,  9,  2700.00,  55, 'I can clean the data and build the dashboard.',                                 '2026-07-18', 'Rejected'),
-- Project 10
(10, 8,  4600.00, 110, 'Speech recognition work for noisy environments.',                               '2026-08-22', 'Accepted'),
(10, 4,  4900.00, 100, 'Deep learning audio models.',                                                   '2026-08-23', 'Rejected'),
-- Project 11 (Open)
(11, 3,  1700.00,  30, 'Text classification and sentiment analysis are my specialty.',                  '2026-10-07', 'Pending'),
(11, 8,  1600.00,  35, 'I can analyse multilingual reviews.',                                           '2026-10-08', 'Pending'),
-- Project 12 (Open)
(12, 11, 8700.00, 120, 'Lane detection with real-time optimisation.',                                   '2026-10-22', 'Pending'),
(12, 2,  8800.00, 130, 'OpenCV and YOLO based lane detection.',                                         '2026-10-23', 'Pending'),
(12, 4,  9000.00, 115, 'CNN based approach with strong accuracy.',                                      '2026-10-25', 'Pending'),
-- Project 13 (Cancelled)
(13, 1,  2400.00,  30, 'I can build the prototype quickly.',                                            '2026-03-12', 'Withdrawn'),
-- Project 14 (Open)
(14, 6,  2000.00,  40, 'Forecast dashboards in Power BI.',                                              '2026-11-12', 'Pending'),
(14, 9,  2100.00,  45, 'Forecasting with clean data pipelines.',                                        '2026-11-13', 'Pending');

/* ---------------------------------------------------------------------
   14. Assignment  (10 rows)  one per accepted proposal
   --------------------------------------------------------------------- */
INSERT INTO Assignment (ProjectID, FreelancerID, ProposalID, StartDate, EndDate, AgreedAmount, AssignmentStatus) VALUES
(1,  1,  1,  '2026-01-15', '2026-02-28', 3200.00, 'Completed'),
(2,  4,  4,  '2026-01-28', '2026-04-15', 5800.00, 'Completed'),
(3,  9,  7,  '2026-02-10', '2026-04-25', 5200.00, 'Completed'),
(4,  7,  9,  '2026-02-20', '2026-06-10', 7600.00, 'Completed'),
(5,  3,  12, '2026-03-05', '2026-04-30', 2800.00, 'Completed'),
(6,  2,  14, '2026-04-15', '2026-08-10', 4200.00, 'Completed'),
(7,  1,  16, '2026-05-16', NULL,         3800.00, 'Active'),
(8,  10, 18, '2026-06-05', NULL,         4900.00, 'Active'),
(9,  6,  20, '2026-07-20', NULL,         2600.00, 'Active'),
(10, 8,  22, '2026-08-25', NULL,         4600.00, 'Active');

/* ---------------------------------------------------------------------
   15. Payment  (17 rows)  platform fee = 10% of each payment
   --------------------------------------------------------------------- */
INSERT INTO Payment (AssignmentID, Amount, PlatformFee, PaymentDate, PaymentMethod, PaymentStatus, VerifiedByAdminID) VALUES
(1,  1600.00, 160.00, '2026-01-16', 'Credit Card',  'Paid',    1),
(1,  1600.00, 160.00, '2026-03-01', 'Credit Card',  'Paid',    1),
(2,  2900.00, 290.00, '2026-01-29', 'Bank Transfer','Paid',    2),
(2,  2900.00, 290.00, '2026-04-16', 'Bank Transfer','Paid',    2),
(3,  2600.00, 260.00, '2026-02-11', 'PayPal',       'Paid',    3),
(3,  2600.00, 260.00, '2026-04-26', 'PayPal',       'Paid',    3),
(4,  3800.00, 380.00, '2026-02-21', 'Bank Transfer','Paid',    4),
(4,  3800.00, 380.00, '2026-06-11', 'Bank Transfer','Paid',    4),
(5,  2800.00, 280.00, '2026-05-01', 'Credit Card',  'Paid',    1),
(6,  2100.00, 210.00, '2026-04-16', 'PayPal',       'Paid',    5),
(6,  2100.00, 210.00, '2026-08-11', 'PayPal',       'Paid',    5),
(7,  1900.00, 190.00, '2026-05-17', 'Credit Card',  'Paid',    2),
(7,  1900.00, 190.00, '2026-11-20', 'Credit Card',  'Pending', NULL),
(8,  2450.00, 245.00, '2026-06-06', 'Bank Transfer','Paid',    3),
(9,  1300.00, 130.00, '2026-07-21', 'PayPal',       'Paid',    6),
(10, 2300.00, 230.00, '2026-08-26', 'Bank Transfer','Failed',  NULL),
(10, 2300.00, 230.00, '2026-08-28', 'Bank Transfer','Paid',    4);

/* ---------------------------------------------------------------------
   16. Review  (12 rows)  one client review + one freelancer review
       for each of the six completed assignments
   --------------------------------------------------------------------- */
INSERT INTO Review (AssignmentID, ReviewerType, Rating, Comment, ReviewDate) VALUES
(1, 'Client',     5, 'Excellent model accuracy and delivered ahead of schedule.',          '2026-03-02'),
(1, 'Freelancer', 5, 'Clear requirements and prompt payments.',                            '2026-03-03'),
(2, 'Client',     5, 'Outstanding work on a difficult medical imaging task.',              '2026-04-18'),
(2, 'Freelancer', 4, 'Good client, feedback was sometimes slow.',                          '2026-04-19'),
(3, 'Client',     4, 'Great recommendations, minor delays near the end.',                  '2026-04-27'),
(3, 'Freelancer', 5, 'Very organised client with a clean dataset.',                        '2026-04-28'),
(4, 'Client',     5, 'Robust fraud model with solid monitoring setup.',                    '2026-06-12'),
(4, 'Freelancer', 5, 'Professional and responsive throughout the project.',                '2026-06-13'),
(5, 'Client',     4, 'Chatbot works well, handled most student questions.',                '2026-05-02'),
(5, 'Freelancer', 4, 'Pleasant to work with, payment was a little late.',                  '2026-05-03'),
(6, 'Client',     4, 'Good detection accuracy, documentation could be better.',            '2026-08-12'),
(6, 'Freelancer', 5, 'Supportive client who provided plenty of sample images.',            '2026-08-13');

/* ---------------------------------------------------------------------
   17. Complaint  (10 rows)
       Exactly one of RaisedByClientID / RaisedByFreelancerID is filled.
   --------------------------------------------------------------------- */
INSERT INTO Complaint (AssignmentID, RaisedByType, RaisedByClientID, RaisedByFreelancerID, Description, ComplaintStatus, DateRaised, ResolvedDate, ResolutionNotes, HandledByAdminID) VALUES
(1,  'Freelancer', NULL, 1,    'Client requested extra features beyond the agreed scope.',        'Resolved',     '2026-02-10', '2026-02-20', 'Extra features agreed as a separate small task.',          1),
(2,  'Client',     2,    NULL, 'Model accuracy on rare cases lower than expected.',               'Resolved',     '2026-04-17', '2026-04-25', 'Freelancer retrained the model with extra samples.',        1),
(3,  'Freelancer', NULL, 9,    'Client feedback delays caused schedule slips.',                   'Resolved',     '2026-03-20', '2026-03-28', 'Weekly review calls agreed between both parties.',         2),
(4,  'Client',     4,    NULL, 'Documentation incomplete at project handover.',                   'Resolved',     '2026-06-12', '2026-06-20', 'Freelancer supplied full documentation.',                  3),
(5,  'Freelancer', NULL, 3,    'Payment was released later than agreed.',                         'Resolved',     '2026-04-28', '2026-05-03', 'Payment verified and released by finance admin.',          1),
(6,  'Client',     6,    NULL, 'Dataset not fully cleaned before training.',                      'Dismissed',    '2026-08-12', '2026-08-18', 'Data cleaning was outside the agreed project scope.',      4),
(7,  'Client',     7,    NULL, 'Milestone update overdue.',                                       'Under Review', '2026-10-28', NULL,         NULL,                                               2),
(8,  'Freelancer', NULL, 10,   'Scope increased without a budget change.',                        'Under Review', '2026-11-05', NULL,         NULL,                                               5),
(9,  'Client',     8,    NULL, 'Dashboard colours do not match our branding.',                    'Open',         '2026-11-10', NULL,         NULL,                                               NULL),
(10, 'Freelancer', NULL, 8,    'First payment attempt failed.',                                   'Resolved',     '2026-08-26', '2026-08-28', 'Payment retried successfully and verified.',               4);


/* Dedicated local testing accounts and an open project (no proposals yet). */
INSERT INTO UserAccount (Email, PasswordHash, UserRole, IsActive) VALUES ('proposal.client@example.test', 'AQAAAAIAAYagAAAAENMssWYdVzA626GwwgHyM0A5RK3I1tfVNIZfCySR7rwxl+yCLGuLCEzvEAucMFb6uA==', 'Client', 1);
INSERT INTO UserAccount (Email, PasswordHash, UserRole, IsActive) VALUES ('proposal.alex@example.test', 'AQAAAAIAAYagAAAAEE9U8FZZgLsKHWk3svmDN76rSJb6Zj4EUGCOwPu9aFTrxPsKVOliYYeUbS6FCpzm/w==', 'Freelancer', 1);
INSERT INTO UserAccount (Email, PasswordHash, UserRole, IsActive) VALUES ('proposal.sam@example.test', 'AQAAAAIAAYagAAAAECfnS5PM3+BVYqjQuYzcFnQtp7sfB0K5ijurS2v6Ex3mNTG1gZTUM/I4wfdNRgEYww==', 'Freelancer', 1);
INSERT INTO Client (UserID, OrganizationName, ContactPerson, Country, Industry, AccountStatus)
SELECT UserID, 'Demo AI Studio', 'Demo Client', 'Sri Lanka', 'Technology', 'Active' FROM UserAccount WHERE Email='proposal.client@example.test';
INSERT INTO Freelancer (UserID, FirstName, LastName, Country, HourlyRate, Bio, AccountStatus)
SELECT UserID, CASE WHEN Email='proposal.alex@example.test' THEN 'Alex' ELSE 'Sam' END, 'Demo', 'Sri Lanka', 2500, 'Experienced AI developer specializing in chatbot development.', 'Active' FROM UserAccount WHERE Email IN ('proposal.alex@example.test','proposal.sam@example.test');
INSERT OR IGNORE INTO AISkillCategory (CategoryName) VALUES ('Demo AI Development');
INSERT OR IGNORE INTO AISkill (CategoryID, SkillName) SELECT CategoryID, 'Demo Chatbot Development' FROM AISkillCategory WHERE CategoryName='Demo AI Development';
INSERT INTO FreelancerSkill (FreelancerID, SkillID, ProficiencyLevel, YearsExperience)
SELECT f.FreelancerID, s.SkillID, 'Advanced', 3 FROM Freelancer f JOIN UserAccount u ON u.UserID=f.UserID CROSS JOIN AISkill s WHERE u.Email IN ('proposal.alex@example.test','proposal.sam@example.test') AND s.SkillName='Demo Chatbot Development';
INSERT INTO Project (ClientID, Title, Description, Budget, Deadline, ProjectStatus)
SELECT c.ClientID, 'TEST - AI Customer Support Chatbot', 'Build an AI chatbot for customer support.', 75000, DATE('now','+60 days'), 'Open' FROM Client c JOIN UserAccount u ON u.UserID=c.UserID WHERE u.Email='proposal.client@example.test';
INSERT INTO ProjectRequirement (ProjectID, SkillID, RequiredLevel)
SELECT p.ProjectID, s.SkillID, 'Intermediate' FROM Project p JOIN Client c ON c.ClientID=p.ClientID JOIN UserAccount u ON u.UserID=c.UserID CROSS JOIN AISkill s WHERE u.Email='proposal.client@example.test' AND p.Title='TEST - AI Customer Support Chatbot' AND s.SkillName='Demo Chatbot Development';

UPDATE Client SET ApprovedByAdminID = 1 WHERE UserID = (SELECT UserID FROM UserAccount WHERE Email = 'proposal.client@example.test');
UPDATE Freelancer SET ApprovedByAdminID = 1 WHERE UserID IN (SELECT UserID FROM UserAccount WHERE Email IN ('proposal.alex@example.test', 'proposal.sam@example.test'));

/* ---------------------------------------------------------------------
   VERIFY: row count for every table
   --------------------------------------------------------------------- */
SELECT 'UserAccount' AS TableName, COUNT(*) AS Rows FROM UserAccount
UNION ALL SELECT 'Admin',              COUNT(*) FROM Admin
UNION ALL SELECT 'Manager',            COUNT(*) FROM Manager
UNION ALL SELECT 'Freelancer',         COUNT(*) FROM Freelancer
UNION ALL SELECT 'Client',             COUNT(*) FROM Client
UNION ALL SELECT 'AISkillCategory',    COUNT(*) FROM AISkillCategory
UNION ALL SELECT 'AISkill',            COUNT(*) FROM AISkill
UNION ALL SELECT 'AIService',          COUNT(*) FROM AIService
UNION ALL SELECT 'FreelancerSkill',    COUNT(*) FROM FreelancerSkill
UNION ALL SELECT 'FreelancerService',  COUNT(*) FROM FreelancerService
UNION ALL SELECT 'Project',            COUNT(*) FROM Project
UNION ALL SELECT 'ProjectRequirement', COUNT(*) FROM ProjectRequirement
UNION ALL SELECT 'Proposal',           COUNT(*) FROM Proposal
UNION ALL SELECT 'Assignment',         COUNT(*) FROM Assignment
UNION ALL SELECT 'Payment',            COUNT(*) FROM Payment
UNION ALL SELECT 'Review',             COUNT(*) FROM Review
UNION ALL SELECT 'Complaint',          COUNT(*) FROM Complaint;
