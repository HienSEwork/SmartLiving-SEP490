package com.smartliving.modules.minihouse.application.service;

import com.smartliving.modules.minihouse.api.http.response.MiniHouseResponse;
import org.springframework.stereotype.Service;

import java.util.List;

@Service
public class MiniHouseService {
    public List<MiniHouseResponse> findAll() {
        return List.of(
                new MiniHouseResponse("house_001", "SmartLiving Riverside", "Ninh Kieu, Can Tho", 12, 9),
                new MiniHouseResponse("house_002", "SmartLiving Garden", "Cai Rang, Can Tho", 8, 5)
        );
    }
}
