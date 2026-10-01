import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { MiniHouse, PropertyListingItem } from "../../domain/entities/minihouse";

const FALLBACK_LISTINGS: PropertyListingItem[] = [
  {
    id: "p1",
    type: "Mini-house",
    title: "Garden View Mini-House",
    miniHouseName: "SmartLiving Oasis Da Nang",
    address: "128 Vo Nguyen Giap, Son Tra",
    district: "Son Tra",
    city: "Da Nang",
    beds: 2,
    baths: 1,
    area: 60,
    price: 450,
    deposit: 450,
    image: "/assets/properties/garden-mini-house.jpg",
    gallery: [
      "/assets/properties/garden-mini-house.jpg",
      "/assets/hero-banner.jpg",
      "/assets/properties/modern-mini-house.jpg",
    ],
    status: "AVAILABLE",
    featured: true,
    rating: 4.95,
    reviewsCount: 38,
    ecoScore: 94,
    amenities: [
      "Solar Power",
      "Green Balcony",
      "Air Conditioning",
      "High-speed Wifi",
      "Swimming Pool",
      "Smart Lock",
      "Kitchenette",
    ],
    description:
      "Modern eco-friendly mini-house with a private tropical garden patio and floor-to-ceiling glass doors. Enjoy natural lighting, energy-efficient inverter appliances, and direct access to resort-grade amenities.",
  },
  {
    id: "p2",
    type: "Room",
    title: "Cozy Room with Balcony",
    miniHouseName: "SmartLiving Skyline Saigon",
    address: "45 Nguyen Huu Canh, Binh Thanh",
    district: "Binh Thanh",
    city: "Ho Chi Minh City",
    beds: 1,
    baths: 1,
    area: 25,
    price: 280,
    deposit: 280,
    image: "/assets/properties/cozy-room-balcony.jpg",
    gallery: [
      "/assets/properties/cozy-room-balcony.jpg",
      "/assets/properties/bright-room-campus.jpg",
    ],
    status: "AVAILABLE",
    featured: true,
    rating: 4.88,
    reviewsCount: 24,
    ecoScore: 88,
    amenities: [
      "City View Balcony",
      "Air Conditioning",
      "High-speed Wifi",
      "Dedicated Workspace",
      "Washing Machine",
      "Elevator",
    ],
    description:
      "Bright, naturally ventilated room on high floor with a cozy balcony overlooking lush urban gardens. Fully furnished with solid oak furniture, Queen bed, and modern ensuite bathroom.",
  },
  {
    id: "p3",
    type: "Mini-house",
    title: "Modern Mini-House",
    miniHouseName: "SmartLiving Westlake Retreat",
    address: "88 Dang Thai Mai, Tay Ho",
    district: "Tay Ho",
    city: "Hanoi",
    beds: 3,
    baths: 2,
    area: 90,
    price: 720,
    deposit: 1000,
    image: "/assets/properties/modern-mini-house.jpg",
    gallery: [
      "/assets/properties/modern-mini-house.jpg",
      "/assets/properties/garden-mini-house.jpg",
    ],
    status: "AVAILABLE",
    featured: true,
    rating: 4.98,
    reviewsCount: 42,
    ecoScore: 96,
    amenities: [
      "Private Courtyard",
      "Smart Home Automation",
      "Solar Water Heater",
      "Parking Garage",
      "Full Modern Kitchen",
      "Bathtub",
      "24/7 Security",
    ],
    description:
      "Premium standalone mini-house surrounded by tropical vegetation in the serene West Lake area. Features Scandinavian interior design, smart lighting system, and low-energy consumption climate control.",
  },
  {
    id: "p4",
    type: "Room",
    title: "Bright Room Near Campus",
    miniHouseName: "SmartLiving University Hub",
    address: "240 Ngu Hanh Son, Ngu Hanh Son",
    district: "Ngu Hanh Son",
    city: "Da Nang",
    beds: 1,
    baths: 1,
    area: 20,
    price: 260,
    deposit: 260,
    image: "/assets/properties/bright-room-campus.jpg",
    gallery: [
      "/assets/properties/bright-room-campus.jpg",
      "/assets/properties/cozy-room-balcony.jpg",
    ],
    status: "AVAILABLE",
    featured: true,
    rating: 4.82,
    reviewsCount: 19,
    ecoScore: 85,
    amenities: [
      "Study Desk & Chair",
      "High-speed Fiber Wifi",
      "Air Conditioning",
      "Shared Kitchen",
      "Rooftop Terrace",
      "Bicycle Parking",
    ],
    description:
      "Efficient, sunlit studio-style room ideally located within 5 minutes walking distance to campus and tech hub. Equipped with ergonomic study workstation and soundproof double-glazed window.",
  },
  {
    id: "p5",
    type: "Apartment",
    title: "Eco Panoramic Loft Apartment",
    miniHouseName: "SmartLiving Green Tower",
    address: "15 Tran Phu, Hai Chau",
    district: "Hai Chau",
    city: "Da Nang",
    beds: 2,
    baths: 2,
    area: 75,
    price: 520,
    deposit: 600,
    image: "/assets/hero-banner.jpg",
    gallery: ["/assets/hero-banner.jpg", "/assets/properties/garden-mini-house.jpg"],
    status: "AVAILABLE",
    featured: false,
    rating: 4.92,
    reviewsCount: 15,
    ecoScore: 92,
    amenities: [
      "Panoramic River View",
      "Gym & Yoga Studio",
      "Smart Energy Monitor",
      "EV Charging Station",
      "Air Conditioning",
      "Infinity Pool",
    ],
    description:
      "High-ceiling loft apartment with expansive river view and cross-ventilation design reducing AC reliance by 40%. Premium fittings, granite kitchen counter, and integrated smart living panel.",
  },
  {
    id: "p6",
    type: "Room",
    title: "Minimalist Garden Studio",
    miniHouseName: "SmartLiving Oasis Da Nang",
    address: "128 Vo Nguyen Giap, Son Tra",
    district: "Son Tra",
    city: "Da Nang",
    beds: 1,
    baths: 1,
    area: 28,
    price: 310,
    deposit: 310,
    image: "/assets/properties/garden-mini-house.jpg",
    gallery: ["/assets/properties/garden-mini-house.jpg"],
    status: "AVAILABLE",
    featured: false,
    rating: 4.79,
    reviewsCount: 11,
    ecoScore: 90,
    amenities: [
      "Garden Access",
      "Silent Inverter AC",
      "Kitchenette",
      "Keyless Entry",
      "High-speed Wifi",
    ],
    description:
      "A peaceful ground-floor studio surrounded by botanical landscaping. Perfect for remote workers and solo professionals seeking serenity and nature.",
  },
];

const FALLBACK_MINIHOUSES: MiniHouse[] = [
  {
    id: "mh-001",
    name: "SmartLiving Oasis Da Nang",
    address: "128 Vo Nguyen Giap, Son Tra",
    district: "Son Tra",
    city: "Da Nang",
    verificationStatus: "VERIFIED",
    roomCount: 12,
    occupiedRooms: 10,
    image: "/assets/properties/garden-mini-house.jpg",
    priceFrom: 310,
    tags: ["Eco-Living", "Resort Pool", "Solar Powered"],
    description: "Eco-certified residential enclave located 200m from My Khe beach with communal gardens and rooftop solar array.",
    amenities: ["Swimming Pool", "Solar Energy", "24/7 Security", "Coworking Space"],
  },
  {
    id: "mh-002",
    name: "SmartLiving Skyline Saigon",
    address: "45 Nguyen Huu Canh, Binh Thanh",
    district: "Binh Thanh",
    city: "Ho Chi Minh City",
    verificationStatus: "VERIFIED",
    roomCount: 18,
    occupiedRooms: 15,
    image: "/assets/properties/cozy-room-balcony.jpg",
    priceFrom: 280,
    tags: ["Central Location", "Sky Garden", "Fiber Internet"],
    description: "Boutique residential building with green facade and rainwater harvesting system in Binh Thanh district.",
    amenities: ["Elevator", "Sky Garden", "Smart Locks", "Fitness Corner"],
  },
  {
    id: "mh-003",
    name: "SmartLiving Westlake Retreat",
    address: "88 Dang Thai Mai, Tay Ho",
    district: "Tay Ho",
    city: "Hanoi",
    verificationStatus: "VERIFIED",
    roomCount: 8,
    occupiedRooms: 7,
    image: "/assets/properties/modern-mini-house.jpg",
    priceFrom: 650,
    tags: ["Lake Breeze", "Private Courtyard", "Smart Home"],
    description: "Exclusive cluster of eco-modern mini-villas situated in the tranquil expatriate quarter of West Lake.",
    amenities: ["Private Patio", "Air Filtration", "Fire Safety", "Parking"],
  },
  {
    id: "mh-004",
    name: "SmartLiving University Hub",
    address: "240 Ngu Hanh Son, Ngu Hanh Son",
    district: "Ngu Hanh Son",
    city: "Da Nang",
    verificationStatus: "VERIFIED",
    roomCount: 24,
    occupiedRooms: 21,
    image: "/assets/properties/bright-room-campus.jpg",
    priceFrom: 220,
    tags: ["Student Friendly", "High Speed Wifi", "Study Lounge"],
    description: "Modern, secure student & young professional living community with 24/7 access control and quiet study zones.",
    amenities: ["Shared Kitchen", "Study Hub", "Laundromat", "Bike Station"],
  },
];

export async function fetchPropertyListings(): Promise<PropertyListingItem[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/minihouses`);
    if (res.ok) {
      const envelope = await res.json();
      if (envelope.success && Array.isArray(envelope.data) && envelope.data.length > 0) {
        // Map backend MiniHouses into PropertyListingItems if available
        return envelope.data.map((item: any, idx: number) => {
          const fallback = FALLBACK_LISTINGS[idx % FALLBACK_LISTINGS.length];
          return {
            ...fallback,
            id: item.id || fallback.id,
            miniHouseName: item.name || fallback.miniHouseName,
            address: item.address || fallback.address,
            city: item.city || fallback.city,
            district: item.district || fallback.district,
          };
        });
      }
    }
  } catch {
    // Graceful fallback to rich listings
  }
  return FALLBACK_LISTINGS;
}

export async function fetchMiniHouses(): Promise<MiniHouse[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/minihouses`);
    if (res.ok) {
      const envelope = await res.json();
      if (envelope.success && Array.isArray(envelope.data) && envelope.data.length > 0) {
        return envelope.data.map((item: any, idx: number) => {
          const fb = FALLBACK_MINIHOUSES[idx % FALLBACK_MINIHOUSES.length];
          return {
            id: item.id,
            name: item.name,
            address: item.address,
            district: item.district ?? fb.district,
            city: item.city ?? fb.city,
            verificationStatus: item.verificationStatus ?? "VERIFIED",
            roomCount: item.roomCount ?? fb.roomCount,
            occupiedRooms: item.occupiedRooms ?? fb.occupiedRooms,
            image: fb.image,
            priceFrom: fb.priceFrom,
            tags: fb.tags,
            description: fb.description,
            amenities: fb.amenities,
          };
        });
      }
    }
  } catch {
    // Graceful fallback
  }
  return FALLBACK_MINIHOUSES;
}
