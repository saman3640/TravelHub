-- One database per service (ADR-002). The init script runs once, on an empty volume.
CREATE DATABASE travelhub_wallet OWNER travelhub;
CREATE DATABASE travelhub_reservation OWNER travelhub;
