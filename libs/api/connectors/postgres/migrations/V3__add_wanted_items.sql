-- Things people want to buy. Prices are US dollars.
CREATE TABLE wanted_items (
    id uuid NOT NULL,
    user_id uuid NOT NULL,
    text character varying(2000) NOT NULL,
    note character varying(1000),
    target_price numeric(10,2),
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_wanted_items PRIMARY KEY (id),
    CONSTRAINT fk_wanted_items_users_user_id FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
);

CREATE INDEX ix_wanted_items_user_id ON wanted_items (user_id);
