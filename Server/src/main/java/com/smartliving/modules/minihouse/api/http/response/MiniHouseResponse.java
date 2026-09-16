package com.smartliving.modules.minihouse.api.http.response;

public record MiniHouseResponse(String id, String name, String address, int roomCount, int occupiedRooms) {}
