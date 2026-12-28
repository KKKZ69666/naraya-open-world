class_name VehicleCatalog
extends RefCounted

enum VehicleType { SMALL_MOTORCYCLE, SCOOTER, SEDAN, PICKUP_TRUCK, CITY_VAN }

static func get_spec(vtype: int) -> Dictionary:
	match vtype:
		VehicleType.SMALL_MOTORCYCLE:
			return {
				"type": vtype, "name": "Kira 125", "max_speed": 26.0, "reverse_speed": 4.5,
				"accel": 13.5, "brake": 18.0, "turn_speed": 112.0, "durability": 75.0,
				"width": 0.78, "height": 1.15, "length": 2.05, "pitch": 1.45, "two_wheeler": true
			}
		VehicleType.SCOOTER:
			return {
				"type": vtype, "name": "Nara Matic", "max_speed": 20.0, "reverse_speed": 4.0,
				"accel": 11.0, "brake": 16.0, "turn_speed": 128.0, "durability": 65.0,
				"width": 0.74, "height": 1.12, "length": 1.85, "pitch": 1.75, "two_wheeler": true
			}
		VehicleType.SEDAN:
			return {
				"type": vtype, "name": "Surya Sedan", "max_speed": 28.0, "reverse_speed": 8.5,
				"accel": 10.5, "brake": 19.0, "turn_speed": 76.0, "durability": 120.0,
				"width": 1.85, "height": 1.42, "length": 4.25, "pitch": 0.95, "two_wheeler": false
			}
		VehicleType.PICKUP_TRUCK:
			return {
				"type": vtype, "name": "Bima Pickup", "max_speed": 23.0, "reverse_speed": 7.5,
				"accel": 8.2, "brake": 16.0, "turn_speed": 62.0, "durability": 165.0,
				"width": 2.05, "height": 1.72, "length": 4.85, "pitch": 0.76, "two_wheeler": false
			}
		_:
			return {
				"type": VehicleType.CITY_VAN, "name": "Angkot Naraya", "max_speed": 21.0, "reverse_speed": 6.5,
				"accel": 7.5, "brake": 15.0, "turn_speed": 58.0, "durability": 180.0,
				"width": 2.0, "height": 2.05, "length": 4.6, "pitch": 0.72, "two_wheeler": false
			}
