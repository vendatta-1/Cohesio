-- Creates the local development Academy database alongside the default Control Plane database
-- defined by POSTGRES_DB (cohesio_control_plane), mirroring Cohesio's Control Plane vs. Academy Data Plane separation.
SELECT 'CREATE DATABASE cohesio_academy_dev'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'cohesio_academy_dev')\gexec
