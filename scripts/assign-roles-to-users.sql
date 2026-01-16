-- Назначение ролей пользователям
BEGIN;

-- Находим ID ролей и пользователей
DO $$
DECLARE
    admin_role_id uuid;
    admin_user_id uuid;
    doctor_role_id uuid;
    doctor_user_id uuid;
    nurse_role_id uuid;
    nurse_user_id uuid;
BEGIN
    -- Получаем ID ролей
    SELECT id INTO admin_role_id FROM identity.asp_net_roles WHERE normalized_name = 'ADMIN' LIMIT 1;
    SELECT id INTO doctor_role_id FROM identity.asp_net_roles WHERE normalized_name = 'DOCTOR' LIMIT 1;
    SELECT id INTO nurse_role_id FROM identity.asp_net_roles WHERE normalized_name = 'NURSE' LIMIT 1;
    
    -- Получаем ID пользователей
    SELECT id INTO admin_user_id FROM identity.asp_net_users WHERE normalized_email = 'ADMIN@REHABCENTER.LOCAL' LIMIT 1;
    SELECT id INTO doctor_user_id FROM identity.asp_net_users WHERE normalized_email = 'DOCTOR@REHABCENTER.LOCAL' LIMIT 1;
    SELECT id INTO nurse_user_id FROM identity.asp_net_users WHERE normalized_email = 'NURSE@REHABCENTER.LOCAL' LIMIT 1;
    
    -- Назначаем роли, если их еще нет
    IF admin_role_id IS NOT NULL AND admin_user_id IS NOT NULL THEN
        INSERT INTO identity.asp_net_user_roles (user_id, role_id)
        SELECT admin_user_id, admin_role_id
        WHERE NOT EXISTS (
            SELECT 1 FROM identity.asp_net_user_roles 
            WHERE user_id = admin_user_id AND role_id = admin_role_id
        );
        RAISE NOTICE 'Назначена роль Admin пользователю admin@rehabcenter.local';
    END IF;
    
    IF doctor_role_id IS NOT NULL AND doctor_user_id IS NOT NULL THEN
        INSERT INTO identity.asp_net_user_roles (user_id, role_id)
        SELECT doctor_user_id, doctor_role_id
        WHERE NOT EXISTS (
            SELECT 1 FROM identity.asp_net_user_roles 
            WHERE user_id = doctor_user_id AND role_id = doctor_role_id
        );
        RAISE NOTICE 'Назначена роль Doctor пользователю doctor@rehabcenter.local';
    END IF;
    
    IF nurse_role_id IS NOT NULL AND nurse_user_id IS NOT NULL THEN
        INSERT INTO identity.asp_net_user_roles (user_id, role_id)
        SELECT nurse_user_id, nurse_role_id
        WHERE NOT EXISTS (
            SELECT 1 FROM identity.asp_net_user_roles 
            WHERE user_id = nurse_user_id AND role_id = nurse_role_id
        );
        RAISE NOTICE 'Назначена роль Nurse пользователю nurse@rehabcenter.local';
    END IF;
END $$;

-- Проверка результата
SELECT 
    u.email,
    r.name as role_name,
    r.normalized_name
FROM identity.asp_net_users u
LEFT JOIN identity.asp_net_user_roles ur ON u.id = ur.user_id
LEFT JOIN identity.asp_net_roles r ON ur.role_id = r.id
WHERE u.email IN ('admin@rehabcenter.local', 'doctor@rehabcenter.local', 'nurse@rehabcenter.local')
ORDER BY u.email, r.name;

COMMIT;

