-- Run against: policy_staging
DO $$
BEGIN
    IF to_regclass('public.policies') IS NULL THEN
        RAISE EXCEPTION 'Table "policies" does not exist yet in policy_staging. Start policy-service (or run EF migrations) first.';
    END IF;
END $$;

INSERT INTO policies (
    number, holder_id, holder_name, type, product,
    coverage, covered_codes, excluded_codes,
    "limit", deductible, valid_from, valid_to
)
VALUES
-- Matching CLM-1001 .. CLM-1010
(
    'POL-CAR-1001', '40000000-0000-0000-0000-000000000001', 'client1@test.com', 'CAR', 'Auto Kasko Basic',
    ARRAY['Collision', 'Glass', 'Side Mirrors']::text[],
    ARRAY['CAR_COLLISION', 'CAR_GLASS', 'CAR_MIRROR']::text[],
    ARRAY['RACING', 'INTOXICATION']::text[],
    15000.00, 150.00, CURRENT_DATE - 180, CURRENT_DATE + 185
),
(
    'POL-CAR-1002', '40000000-0000-0000-0000-000000000002', 'client2@test.com', 'CAR', 'Auto Kasko Plus',
    ARRAY['Collision', 'Parking Damage', 'Glass', 'Theft']::text[],
    ARRAY['CAR_COLLISION', 'CAR_PARKING', 'CAR_GLASS', 'CAR_THEFT']::text[],
    ARRAY['RACING', 'INTOXICATION']::text[],
    25000.00, 200.00, CURRENT_DATE - 120, CURRENT_DATE + 245
),
(
    'POL-HOME-1003', '40000000-0000-0000-0000-000000000003', 'client3@test.com', 'HOME', 'Dom Comfort',
    ARRAY['Water Damage', 'Fire', 'Storm', 'Burglary']::text[],
    ARRAY['HOME_WATER', 'HOME_FIRE', 'HOME_STORM', 'HOME_BURGLARY']::text[],
    ARRAY['NEGLECT', 'WEAR_AND_TEAR']::text[],
    80000.00, 300.00, CURRENT_DATE - 200, CURRENT_DATE + 165
),
(
    'POL-TRAVEL-1004', '40000000-0000-0000-0000-000000000004', 'client4@test.com', 'TRAVEL', 'Potovanje Svet',
    ARRAY['Medical Emergency', 'Delayed Baggage', 'Lost Luggage']::text[],
    ARRAY['TRAVEL_MEDICAL', 'TRAVEL_BAGGAGE_DELAY', 'TRAVEL_BAGGAGE_LOSS']::text[],
    ARRAY['VOLUNTARY_CANCELLATION', 'EXTREME_SPORTS']::text[],
    10000.00, 50.00, CURRENT_DATE - 45, CURRENT_DATE + 320
),
(
    'POL-HEALTH-1005', '40000000-0000-0000-0000-000000000005', 'client5@test.com', 'HEALTH', 'Zdravje Extra',
    ARRAY['Emergency Dental', 'Specialist Visit', 'Diagnostics']::text[],
    ARRAY['HEALTH_DENTAL_EMERGENCY', 'HEALTH_SPECIALIST', 'HEALTH_DIAGNOSTICS']::text[],
    ARRAY['COSMETIC_SURGERY']::text[],
    20000.00, 0.00, CURRENT_DATE - 150, CURRENT_DATE + 215
),
(
    'POL-CAR-1006', '40000000-0000-0000-0000-000000000006', 'client6@test.com', 'CAR', 'Auto Kasko Basic',
    ARRAY['Collision', 'Glass', 'Roadside Assistance']::text[],
    ARRAY['CAR_COLLISION', 'CAR_GLASS', 'CAR_ROADSIDE']::text[],
    ARRAY['RACING', 'INTOXICATION']::text[],
    18000.00, 100.00, CURRENT_DATE - 90, CURRENT_DATE + 275
),
(
    'POL-HOME-1007', '40000000-0000-0000-0000-000000000007', 'client7@test.com', 'HOME', 'Dom Premium',
    ARRAY['Storm', 'Hail', 'Fire', 'Water Damage']::text[],
    ARRAY['HOME_STORM', 'HOME_HAIL', 'HOME_FIRE', 'HOME_WATER']::text[],
    ARRAY['WAR', 'WEAR_AND_TEAR']::text[],
    120000.00, 250.00, CURRENT_DATE - 250, CURRENT_DATE + 115
),
(
    'POL-TRAVEL-1008', '40000000-0000-0000-0000-000000000008', 'client8@test.com', 'TRAVEL', 'Potovanje Evropa',
    ARRAY['Medical Emergency', 'Trip Cancellation (Medical)']::text[],
    ARRAY['TRAVEL_MEDICAL', 'TRAVEL_MEDICAL_CANCEL']::text[],
    ARRAY['VOLUNTARY_CANCELLATION', 'EXTREME_SPORTS']::text[],
    8000.00, 50.00, CURRENT_DATE - 60, CURRENT_DATE + 305
),
(
    'POL-HEALTH-1009', '40000000-0000-0000-0000-000000000009', 'client9@test.com', 'HEALTH', 'Zdravje Rehab',
    ARRAY['Physical Therapy', 'Orthopedics', 'Specialist Visit']::text[],
    ARRAY['HEALTH_PHYSIO', 'HEALTH_ORTHO', 'HEALTH_SPECIALIST']::text[],
    ARRAY['COSMETIC_SURGERY']::text[],
    15000.00, 50.00, CURRENT_DATE - 110, CURRENT_DATE + 255
),
(
    'POL-CAR-1010', '40000000-0000-0000-0000-000000000010', 'client10@test.com', 'CAR', 'Auto Kasko Max',
    ARRAY['Collision', 'Suspension', 'Towing', 'Theft']::text[],
    ARRAY['CAR_COLLISION', 'CAR_SUSPENSION', 'CAR_TOWING', 'CAR_THEFT']::text[],
    ARRAY['RACING', 'INTOXICATION']::text[],
    35000.00, 250.00, CURRENT_DATE - 75, CURRENT_DATE + 290
),

-- Policies for client11 and client12 (no pre-seeded claims yet)
(
    'POL-HOME-1011', '40000000-0000-0000-0000-000000000011', 'client11@test.com', 'HOME', 'Dom Comfort',
    ARRAY['Water Damage', 'Fire', 'Storm']::text[],
    ARRAY['HOME_WATER', 'HOME_FIRE', 'HOME_STORM']::text[],
    ARRAY['WEAR_AND_TEAR']::text[],
    60000.00, 200.00, CURRENT_DATE - 30, CURRENT_DATE + 335
),
(
    'POL-TRAVEL-1012', '40000000-0000-0000-0000-000000000012', 'client12@test.com', 'TRAVEL', 'Potovanje Svet',
    ARRAY['Medical Emergency', 'Delayed Baggage']::text[],
    ARRAY['TRAVEL_MEDICAL', 'TRAVEL_BAGGAGE_DELAY']::text[],
    ARRAY['VOLUNTARY_CANCELLATION']::text[],
    10000.00, 50.00, CURRENT_DATE - 15, CURRENT_DATE + 350
),

-- Extra active policies for client1@test.com (handy for manually submitting new claims in the UI)
(
    'POL-HOME-1101', '40000000-0000-0000-0000-000000000001', 'client1@test.com', 'HOME', 'Dom Comfort',
    ARRAY['Water Damage', 'Fire', 'Storm', 'Glass']::text[],
    ARRAY['HOME_WATER', 'HOME_FIRE', 'HOME_STORM', 'HOME_GLASS']::text[],
    ARRAY['WEAR_AND_TEAR']::text[],
    75000.00, 250.00, CURRENT_DATE - 60, CURRENT_DATE + 305
),
(
    'POL-TRAVEL-1102', '40000000-0000-0000-0000-000000000001', 'client1@test.com', 'TRAVEL', 'Potovanje Svet',
    ARRAY['Medical Emergency', 'Delayed Baggage', 'Lost Luggage']::text[],
    ARRAY['TRAVEL_MEDICAL', 'TRAVEL_BAGGAGE_DELAY', 'TRAVEL_BAGGAGE_LOSS']::text[],
    ARRAY['VOLUNTARY_CANCELLATION']::text[],
    12000.00, 50.00, CURRENT_DATE - 20, CURRENT_DATE + 345
)
ON CONFLICT (number) DO NOTHING;

-- Verify
SELECT number, holder_name, type, product, "limit", deductible, valid_from, valid_to
FROM policies
ORDER BY number;